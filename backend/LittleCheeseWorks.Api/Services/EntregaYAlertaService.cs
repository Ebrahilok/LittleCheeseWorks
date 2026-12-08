using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Repositories;

namespace LittleCheeseWorks.Api.Services;

public interface IEntregaService
{
    Task<List<EntregaDto>> HistorialAsync(int usuarioId, string? estado, int? dias, int limite);
    Task<ResumenEntregasDto> ResumenAsync(int usuarioId);
    Task<EntregaDetalleDto> ObtenerAsync(int id, int usuarioId);
    Task<EntregaDto> CrearAsync(EntregaCrearDto dto, int usuarioId);
    Task<EntregaDto> CambiarEstadoAsync(int id, string estado, int usuarioId);
    Task<ObjetoDto> RegistrarObjetoAsync(int id, ObjetoCrearDto dto, int usuarioId);
}

public class EntregaService(IEntregaRepository entregas, IAlertaRepository alertas,
    ICuartoRepository cuartos, IPuntoRepository puntos) : IEntregaService
{
    private const int RobotPorDefecto = 1;

    // A qué estados se puede pasar desde cada estado. Entregada, Cancelada y Fallida ya no cambian.
    private static readonly Dictionary<string, string[]> Transiciones = new()
    {
        [EstadosEntrega.Pendiente] = [EstadosEntrega.EnRuta, EstadosEntrega.Cancelada],
        [EstadosEntrega.EnRuta] = [EstadosEntrega.Entregada, EstadosEntrega.Cancelada, EstadosEntrega.Fallida],
        [EstadosEntrega.Entregada] = [],
        [EstadosEntrega.Cancelada] = [],
        [EstadosEntrega.Fallida] = [],
    };

    public static bool PuedeCambiar(string actual, string nuevo) =>
        Transiciones.TryGetValue(actual, out var permitidos) && permitidos.Contains(nuevo);

    public async Task<List<EntregaDto>> HistorialAsync(int usuarioId, string? estado, int? dias, int limite)
    {
        if (estado != null && !Transiciones.ContainsKey(estado))
            throw ReglaNegocioException.Invalido(
                $"El estado \"{estado}\" no existe. Usa: {string.Join(", ", Transiciones.Keys)}.");
        limite = Math.Clamp(limite, 1, 200);
        DateTime? desde = dias is > 0 ? DateTime.UtcNow.AddDays(-dias.Value) : null;

        var lista = await entregas.ListarAsync(usuarioId, estado, desde, limite);
        var conteo = await alertas.ContarPorEntregaAsync(lista.Select(e => e.Id));
        return lista.Select(e => ADto(e, conteo.GetValueOrDefault(e.Id))).ToList();
    }

    public async Task<ResumenEntregasDto> ResumenAsync(int usuarioId)
    {
        var todas = await entregas.TodasAsync(usuarioId);
        var terminadas = todas.Where(e => e.Estado == EstadosEntrega.Entregada && e.FechaFin != null).ToList();
        return new ResumenEntregasDto(
            todas.Count,
            terminadas.Count,
            todas.Count(e => e.Estado == EstadosEntrega.Cancelada),
            todas.Count(e => e.Estado == EstadosEntrega.Fallida),
            todas.Count(e => e.Estado == EstadosEntrega.EnRuta || e.Estado == EstadosEntrega.Pendiente),
            terminadas.Count == 0 ? null
                : Math.Round(terminadas.Average(e => (e.FechaFin!.Value - e.FechaInicio).TotalSeconds), 1));
    }

    public async Task<EntregaDetalleDto> ObtenerAsync(int id, int usuarioId)
    {
        var e = await entregas.ObtenerDetalleAsync(id, usuarioId) ?? throw ReglaNegocioException.NoEncontrado("La entrega");
        var lista = await alertas.ListarPorEntregaAsync(id);
        return new EntregaDetalleDto(
            ADto(e, lista.Count),
            e.Objetos.OrderBy(o => o.FechaDeteccion).Select(ObjetoADto).ToList(),
            lista.Select(AlertaService.ADto).ToList());
    }

    public async Task<EntregaDto> CrearAsync(EntregaCrearDto dto, int usuarioId)
    {
        var cuarto = await cuartos.ObtenerAsync(dto.CuartoId, usuarioId)
                     ?? throw ReglaNegocioException.NoEncontrado("El cuarto");
        var robotId = dto.RobotId ?? RobotPorDefecto;
        if (!await entregas.ExisteRobotAsync(robotId))
            throw ReglaNegocioException.NoEncontrado("El robot");

        // Si va a un punto guardado, el destino es el del punto
        decimal x = dto.DestinoX, y = dto.DestinoY;
        if (dto.PuntoId is int puntoId)
        {
            var punto = await puntos.ObtenerAsync(puntoId, usuarioId) ?? throw ReglaNegocioException.NoEncontrado("El punto");
            if (punto.CuartoId != cuarto.Id)
                throw ReglaNegocioException.Invalido("El punto no es de ese cuarto.");
            (x, y) = (punto.X, punto.Y);
        }
        if (x > cuarto.AnchoM || y > cuarto.LargoM)
            throw ReglaNegocioException.Invalido($"El destino queda fuera del cuarto ({cuarto.AnchoM} x {cuarto.LargoM} m).");

        // El robot solo lleva una carga a la vez: si lo mandan a otro lado, la entrega anterior se cancela
        foreach (var anterior in await entregas.ActivasAsync(usuarioId))
        {
            anterior.Estado = EstadosEntrega.Cancelada;
            anterior.FechaFin = DateTime.UtcNow;
        }

        var nueva = new Entrega
        {
            UsuarioId = usuarioId,
            RobotId = robotId,
            PuntoId = dto.PuntoId,
            DestinoX = x,
            DestinoY = y,
            Estado = EstadosEntrega.EnRuta,
            FechaInicio = DateTime.UtcNow,
        };
        await entregas.AgregarAsync(nueva);
        var creada = await entregas.ObtenerDetalleAsync(nueva.Id, usuarioId);
        return ADto(creada!, 0);
    }

    public async Task<EntregaDto> CambiarEstadoAsync(int id, string estado, int usuarioId)
    {
        var e = await entregas.ObtenerAsync(id, usuarioId) ?? throw ReglaNegocioException.NoEncontrado("La entrega");
        if (!Transiciones.ContainsKey(estado))
            throw ReglaNegocioException.Invalido(
                $"El estado \"{estado}\" no existe. Usa: {string.Join(", ", Transiciones.Keys)}.");
        if (e.Estado == estado) return ADto(e, (await alertas.ListarPorEntregaAsync(id)).Count);
        if (!PuedeCambiar(e.Estado, estado))
            throw ReglaNegocioException.Conflicto($"Una entrega {e.Estado} no puede pasar a {estado}.");

        e.Estado = estado;
        if (Transiciones[estado].Length == 0) e.FechaFin = DateTime.UtcNow;
        await entregas.GuardarCambiosAsync();
        return ADto(e, (await alertas.ListarPorEntregaAsync(id)).Count);
    }

    public async Task<ObjetoDto> RegistrarObjetoAsync(int id, ObjetoCrearDto dto, int usuarioId)
    {
        var e = await entregas.ObtenerAsync(id, usuarioId) ?? throw ReglaNegocioException.NoEncontrado("La entrega");
        if (e.Estado != EstadosEntrega.EnRuta)
            throw ReglaNegocioException.Conflicto("Solo se registran objetos mientras la entrega va en ruta.");
        var objeto = new ObjetoDetectado { EntregaId = e.Id, X = dto.X, Y = dto.Y, Ancho = dto.Ancho, Alto = dto.Alto };
        await entregas.AgregarObjetoAsync(objeto);
        return ObjetoADto(objeto);
    }

    private static ObjetoDto ObjetoADto(ObjetoDetectado o) => new(o.Id, o.X, o.Y, o.Ancho, o.Alto, o.FechaDeteccion);

    private static EntregaDto ADto(Entrega e, int totalAlertas) => new(
        e.Id, e.RobotId, e.Robot?.Nombre ?? "", e.PuntoId, e.Punto?.Nombre,
        e.DestinoX, e.DestinoY, e.Estado, e.FechaInicio, e.FechaFin,
        e.FechaFin is DateTime fin ? (int)Math.Round((fin - e.FechaInicio).TotalSeconds) : null,
        e.Objetos.Count, totalAlertas);
}

public interface IAlertaService
{
    Task<List<AlertaDto>> ListarAsync(int usuarioId, bool soloPendientes, int limite);
    Task<AlertaDto> CrearAsync(AlertaCrearDto dto, int usuarioId);
    Task<AlertaDto> AtenderAsync(int id, int usuarioId);
    Task<int> AtenderTodasAsync(int usuarioId);
}

public class AlertaService(IAlertaRepository alertas, IEntregaRepository entregas) : IAlertaService
{
    // Texto que se guarda si el robot solo manda el código
    private static readonly Dictionary<string, string> Descripciones = new()
    {
        ["LOCALIZATION_LOST"] = "El robot perdió su ubicación.",
        ["LOW_BATTERY"] = "Batería baja.",
        ["OBSTACLE_TIMEOUT"] = "Obstáculo en el camino por más de 30 segundos.",
        ["CONNECTION_LOST"] = "Se perdió la conexión con el robot.",
        ["OBJECT_DETECTED"] = "Objeto detectado en el camino.",
    };

    public static string DescripcionDe(string codigo) =>
        Descripciones.GetValueOrDefault(codigo, $"Falla reportada por el robot: {codigo}.");

    public async Task<List<AlertaDto>> ListarAsync(int usuarioId, bool soloPendientes, int limite) =>
        (await alertas.ListarAsync(usuarioId, soloPendientes, Math.Clamp(limite, 1, 200))).Select(ADto).ToList();

    public async Task<AlertaDto> CrearAsync(AlertaCrearDto dto, int usuarioId)
    {
        var entrega = await entregas.ObtenerAsync(dto.EntregaId, usuarioId)
                      ?? throw ReglaNegocioException.NoEncontrado("La entrega");
        var codigo = dto.Codigo.Trim().ToUpperInvariant();
        var descripcion = string.IsNullOrWhiteSpace(dto.Descripcion)
            ? DescripcionDe(codigo)
            : dto.Descripcion.Trim();

        var alerta = new Alerta
        {
            RobotId = entrega.RobotId,
            EntregaId = entrega.Id,
            Codigo = codigo,
            Descripcion = descripcion,
            Fecha = DateTime.UtcNow,
        };
        await alertas.AgregarAsync(alerta);
        return ADto(alerta);
    }

    public async Task<AlertaDto> AtenderAsync(int id, int usuarioId)
    {
        var alerta = await alertas.ObtenerAsync(id, usuarioId) ?? throw ReglaNegocioException.NoEncontrado("La alerta");
        alerta.Atendida = true;
        await alertas.GuardarCambiosAsync();
        return ADto(alerta);
    }

    public async Task<int> AtenderTodasAsync(int usuarioId)
    {
        var pendientes = await alertas.PendientesAsync(usuarioId);
        pendientes.ForEach(a => a.Atendida = true);
        await alertas.GuardarCambiosAsync();
        return pendientes.Count;
    }

    public static AlertaDto ADto(Alerta a) => new(a.Id, a.RobotId, a.EntregaId, a.Codigo, a.Descripcion, a.Fecha, a.Atendida);
}
