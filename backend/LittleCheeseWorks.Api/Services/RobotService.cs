using System.Security.Cryptography;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Filters;
using LittleCheeseWorks.Api.Hubs;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Repositories;
using Microsoft.AspNetCore.SignalR;

namespace LittleCheeseWorks.Api.Services;

public interface IRobotService
{
    Task<List<RobotDto>> ListarAsync(bool soloActivos);
    Task<RobotDto> ObtenerAsync(int id);
    Task<RobotDto> CrearAsync(RobotGuardarDto dto);
    Task<RobotDto> EditarAsync(int id, RobotGuardarDto dto);
    Task<RobotClaveDto> GenerarClaveAsync(int id);
    Task<List<TelemetriaDto>> TelemetriaAsync(int id, int minutos, int limite);
    Task<TelemetriaDto> RecibirTelemetriaAsync(Robot robot, TelemetriaEntradaDto dto, string? ip);
    Task<EventoRobotRespuestaDto> RecibirEventoAsync(Robot robot, EventoRobotDto dto);
}

public class RobotService(IRobotRepository robots, IHubContext<RobotHub> hub) : IRobotService
{
    // Si el robot no manda nada en este tiempo se muestra como desconectado
    public static readonly TimeSpan VentanaEnLinea = TimeSpan.FromSeconds(10);
    // Si el robot repite la misma alerta en la misma entrega antes de esto, no se guarda dos veces
    // (la app también puede guardar la misma alerta que ve por WebSocket).
    private static readonly TimeSpan VentanaDuplicado = TimeSpan.FromSeconds(60);

    public async Task<List<RobotDto>> ListarAsync(bool soloActivos)
    {
        var lista = await robots.ListarAsync(soloActivos);
        var ultimas = await robots.UltimasAsync(lista.Select(r => r.Id));
        return lista.Select(r => ADto(r, ultimas.GetValueOrDefault(r.Id))).ToList();
    }

    public async Task<RobotDto> ObtenerAsync(int id)
    {
        var r = await robots.ObtenerAsync(id) ?? throw ReglaNegocioException.NoEncontrado("El robot");
        var ultimas = await robots.UltimasAsync([id]);
        return ADto(r, ultimas.GetValueOrDefault(id));
    }

    public async Task<RobotDto> CrearAsync(RobotGuardarDto dto)
    {
        var nombre = dto.Nombre.Trim();
        if (await robots.ExisteNombreAsync(nombre))
            throw ReglaNegocioException.Conflicto($"Ya existe un robot llamado \"{nombre}\".");
        var r = new Robot { Nombre = nombre, Version = dto.Version, DireccionIp = dto.DireccionIp, Activo = dto.Activo };
        await robots.AgregarAsync(r);
        return ADto(r, null);
    }

    public async Task<RobotDto> EditarAsync(int id, RobotGuardarDto dto)
    {
        var r = await robots.ObtenerAsync(id) ?? throw ReglaNegocioException.NoEncontrado("El robot");
        var nombre = dto.Nombre.Trim();
        if (await robots.ExisteNombreAsync(nombre, id))
            throw ReglaNegocioException.Conflicto($"Ya existe un robot llamado \"{nombre}\".");
        r.Nombre = nombre;
        r.Version = dto.Version;
        r.DireccionIp = dto.DireccionIp;
        r.Activo = dto.Activo;
        await robots.GuardarCambiosAsync();
        return await ObtenerAsync(id);
    }

    public async Task<RobotClaveDto> GenerarClaveAsync(int id)
    {
        var r = await robots.ObtenerAsync(id) ?? throw ReglaNegocioException.NoEncontrado("El robot");
        // lcw_<id>_<32 bytes aleatorios>. Generar una nueva invalida la anterior.
        var clave = $"lcw_{id}_{Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(24))}";
        r.ClaveHash = ClaveRobotAttribute.Hash(clave);
        r.ClavePista = "..." + clave[^4..];
        await robots.GuardarCambiosAsync();
        return new RobotClaveDto(id, clave,
            "Copia la clave ahora: la API no la vuelve a mostrar. Va en firmware/robot_mini/credenciales.h (CLAVE_API).");
    }

    public async Task<List<TelemetriaDto>> TelemetriaAsync(int id, int minutos, int limite)
    {
        _ = await robots.ObtenerAsync(id) ?? throw ReglaNegocioException.NoEncontrado("El robot");
        var desde = DateTime.UtcNow.AddMinutes(-Math.Clamp(minutos, 1, 7 * 24 * 60));
        return (await robots.TelemetriaAsync(id, desde, Math.Clamp(limite, 1, 5000))).Select(ADto).ToList();
    }

    public async Task<TelemetriaDto> RecibirTelemetriaAsync(Robot robot, TelemetriaEntradaDto dto, string? ip)
    {
        var t = new Telemetria
        {
            RobotId = robot.Id,
            Fecha = DateTime.UtcNow,
            Estado = dto.Estado.Trim().ToUpperInvariant(),
            X = dto.X,
            Y = dto.Y,
            Rumbo = dto.Rumbo,
            Bateria = dto.Bateria,
            DistanciaCm = dto.DistanciaCm is < 0 ? null : dto.DistanciaCm,  // -1 = el sonar no vio nada
            ConCarga = dto.ConCarga,
            Obstaculo = dto.Obstaculo,
        };
        robot.UltimaConexion = t.Fecha;
        if (!string.IsNullOrWhiteSpace(dto.Version)) robot.Version = dto.Version;
        if (!string.IsNullOrWhiteSpace(ip)) robot.DireccionIp = ip;
        await robots.AgregarTelemetriaAsync(t);   // guarda también los cambios del robot

        var salida = ADto(t);
        await hub.Clients.Group(RobotHub.Grupo(robot.Id)).SendAsync("telemetria", salida);
        return salida;
    }

    public async Task<EventoRobotRespuestaDto> RecibirEventoAsync(Robot robot, EventoRobotDto dto)
    {
        var codigo = dto.Codigo.Trim().ToUpperInvariant();
        var entrega = await robots.EntregaEnRutaAsync(robot.Id);
        // La tabla Alertas se consulta por la entrega (así sabe de qué usuario es).
        // Sin entrega en ruta solo se avisa en tiempo real.
        if (entrega is null)
        {
            await hub.Clients.Group(RobotHub.Grupo(robot.Id)).SendAsync("alerta",
                new { robotId = robot.Id, codigo, entregaId = (int?)null, fecha = DateTime.UtcNow });
            return new EventoRobotRespuestaDto(false, null, null, "No hay entrega en ruta: solo se avisó en tiempo real.");
        }
        if (await robots.ExisteAlertaRecienteAsync(entrega.Id, codigo, DateTime.UtcNow - VentanaDuplicado))
            return new EventoRobotRespuestaDto(false, null, entrega.Id, "Esa alerta ya estaba guardada.");

        var alerta = new Alerta
        {
            RobotId = robot.Id,
            EntregaId = entrega.Id,
            Codigo = codigo,
            Descripcion = string.IsNullOrWhiteSpace(dto.Descripcion)
                ? AlertaService.DescripcionDe(codigo)
                : dto.Descripcion.Trim(),
            Fecha = DateTime.UtcNow,
        };
        await robots.AgregarAlertaAsync(alerta);
        await hub.Clients.Group(RobotHub.Grupo(robot.Id)).SendAsync("alerta", AlertaService.ADto(alerta));
        return new EventoRobotRespuestaDto(true, alerta.Id, entrega.Id, "Alerta guardada.");
    }

    public static TelemetriaDto ADto(Telemetria t) =>
        new(t.RobotId, t.Fecha, t.Estado, t.X, t.Y, t.Rumbo, t.Bateria, t.DistanciaCm, t.ConCarga, t.Obstaculo);

    private static RobotDto ADto(Robot r, Telemetria? ultima) => new(
        r.Id, r.Nombre, r.Version, r.DireccionIp, r.Activo, r.ClaveHash != null, r.ClavePista,
        r.UltimaConexion is DateTime u && DateTime.UtcNow - u <= VentanaEnLinea,
        r.UltimaConexion, ultima is null ? null : ADto(ultima));
}

public interface IAdminService
{
    Task<List<UsuarioAdminDto>> UsuariosAsync();
    Task<UsuarioAdminDto> CambiarRolAsync(int id, string rol, int quienPide);
    Task<UsuarioAdminDto> CambiarActivoAsync(int id, bool activo, int quienPide);
}

public class AdminService(IAdminRepository repo) : IAdminService
{
    public async Task<List<UsuarioAdminDto>> UsuariosAsync() =>
        (await repo.UsuariosAsync()).Select(f => ADto(f.Usuario, f.TotalEntregas)).ToList();

    public async Task<UsuarioAdminDto> CambiarRolAsync(int id, string rol, int quienPide)
    {
        if (rol != Roles.Operador && rol != Roles.Administrador)
            throw ReglaNegocioException.Invalido($"El rol tiene que ser {Roles.Operador} o {Roles.Administrador}.");
        var u = await repo.UsuarioAsync(id) ?? throw ReglaNegocioException.NoEncontrado("El usuario");
        if (u.Rol == Roles.Administrador && rol == Roles.Operador)
            await RevisarQueQuedeOtroAdmin(u, quienPide);
        u.Rol = rol;
        await repo.GuardarCambiosAsync();
        return ADto(u, await repo.TotalEntregasAsync(id));
    }

    public async Task<UsuarioAdminDto> CambiarActivoAsync(int id, bool activo, int quienPide)
    {
        var u = await repo.UsuarioAsync(id) ?? throw ReglaNegocioException.NoEncontrado("El usuario");
        if (!activo && u.Rol == Roles.Administrador) await RevisarQueQuedeOtroAdmin(u, quienPide);
        u.Activo = activo;
        await repo.GuardarCambiosAsync();
        return ADto(u, await repo.TotalEntregasAsync(id));
    }

    // Nunca se puede quedar el sistema sin administrador
    private async Task RevisarQueQuedeOtroAdmin(Usuario u, int quienPide)
    {
        if (u.Id == quienPide)
            throw ReglaNegocioException.Conflicto("No puedes quitarte el rol de administrador ni desactivarte a ti mismo.");
        if (await repo.AdministradoresActivosAsync() <= 1)
            throw ReglaNegocioException.Conflicto("Tiene que quedar por lo menos un administrador activo.");
    }

    private static UsuarioAdminDto ADto(Usuario u, int total) =>
        new(u.Id, u.Nombre, u.Email, u.Rol, u.Activo, u.FechaCreacion, total);
}
