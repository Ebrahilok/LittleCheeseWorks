using LittleCheeseWorks.Api.Data;
using LittleCheeseWorks.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LittleCheeseWorks.Api.Repositories;

// Robot conectado: robots, su telemetría, administración de usuarios y análisis.

public interface IRobotRepository
{
    Task<List<Robot>> ListarAsync(bool soloActivos);
    Task<Robot?> ObtenerAsync(int id);
    Task<Robot?> ObtenerPorClaveHashAsync(string hash);
    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null);
    Task<Dictionary<int, Telemetria>> UltimasAsync(IEnumerable<int> robotIds);
    Task<List<Telemetria>> TelemetriaAsync(int robotId, DateTime desde, int limite);
    Task<List<Telemetria>> TelemetriaDeRobotsAsync(IEnumerable<int> robotIds, DateTime desde);
    Task<Entrega?> EntregaEnRutaAsync(int robotId);
    Task<bool> ExisteAlertaRecienteAsync(int entregaId, string codigo, DateTime desde);
    Task AgregarAlertaAsync(Alerta alerta);
    Task AgregarAsync(Robot robot);
    Task AgregarTelemetriaAsync(Telemetria t);
    Task GuardarCambiosAsync();
}

public class RobotRepository(AppDbContext db) : IRobotRepository
{
    public Task<List<Robot>> ListarAsync(bool soloActivos) =>
        db.Robots.AsNoTracking().Where(r => !soloActivos || r.Activo).OrderBy(r => r.Id).ToListAsync();

    public Task<Robot?> ObtenerAsync(int id) => db.Robots.FirstOrDefaultAsync(r => r.Id == id);

    public Task<Robot?> ObtenerPorClaveHashAsync(string hash) =>
        db.Robots.FirstOrDefaultAsync(r => r.ClaveHash == hash && r.Activo);

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null) =>
        db.Robots.AnyAsync(r => r.Nombre == nombre && r.Id != excluirId);

    public async Task<Dictionary<int, Telemetria>> UltimasAsync(IEnumerable<int> robotIds)
    {
        var ids = robotIds.ToList();
        var lista = await db.Telemetrias.AsNoTracking()
            .Where(t => ids.Contains(t.RobotId))
            .GroupBy(t => t.RobotId)
            .Select(g => g.OrderByDescending(t => t.Fecha).First())
            .ToListAsync();
        return lista.ToDictionary(t => t.RobotId);
    }

    public Task<List<Telemetria>> TelemetriaAsync(int robotId, DateTime desde, int limite) =>
        db.Telemetrias.AsNoTracking()
            .Where(t => t.RobotId == robotId && t.Fecha >= desde)
            .OrderByDescending(t => t.Fecha)
            .Take(limite)
            .OrderBy(t => t.Fecha)
            .ToListAsync();

    public Task<List<Telemetria>> TelemetriaDeRobotsAsync(IEnumerable<int> robotIds, DateTime desde)
    {
        var ids = robotIds.ToList();
        return db.Telemetrias.AsNoTracking()
            .Where(t => ids.Contains(t.RobotId) && t.Fecha >= desde)
            .OrderBy(t => t.RobotId).ThenBy(t => t.Fecha)
            .ToListAsync();
    }

    // La entrega que el robot está haciendo ahora (la más reciente en ruta)
    public Task<Entrega?> EntregaEnRutaAsync(int robotId) =>
        db.Entregas.AsNoTracking()
            .Where(e => e.RobotId == robotId && e.Estado == EstadosEntrega.EnRuta && !e.EsDemo)
            .OrderByDescending(e => e.FechaInicio).FirstOrDefaultAsync();

    public Task<bool> ExisteAlertaRecienteAsync(int entregaId, string codigo, DateTime desde) =>
        db.Alertas.AnyAsync(a => a.EntregaId == entregaId && a.Codigo == codigo && a.Fecha >= desde);

    public async Task AgregarAlertaAsync(Alerta alerta)
    {
        db.Alertas.Add(alerta);
        await db.SaveChangesAsync();
    }

    public async Task AgregarAsync(Robot robot)
    {
        db.Robots.Add(robot);
        await db.SaveChangesAsync();
    }

    public async Task AgregarTelemetriaAsync(Telemetria t)
    {
        db.Telemetrias.Add(t);
        await db.SaveChangesAsync();
    }

    public Task GuardarCambiosAsync() => db.SaveChangesAsync();
}

public interface IAdminRepository
{
    Task<List<(Usuario Usuario, int TotalEntregas)>> UsuariosAsync();
    Task<Usuario?> UsuarioAsync(int id);
    Task<int> TotalEntregasAsync(int usuarioId);
    Task<int> AdministradoresActivosAsync();
    Task GuardarCambiosAsync();
}

public class AdminRepository(AppDbContext db) : IAdminRepository
{
    public async Task<List<(Usuario, int)>> UsuariosAsync()
    {
        var filas = await db.Usuarios.AsNoTracking()
            .OrderBy(u => u.Id)
            .Select(u => new { Usuario = u, Total = u.Entregas.Count })
            .ToListAsync();
        return filas.Select(f => (f.Usuario, f.Total)).ToList();
    }

    public Task<Usuario?> UsuarioAsync(int id) => db.Usuarios.FirstOrDefaultAsync(u => u.Id == id);

    public Task<int> TotalEntregasAsync(int usuarioId) => db.Entregas.CountAsync(e => e.UsuarioId == usuarioId);

    public Task<int> AdministradoresActivosAsync() =>
        db.Usuarios.CountAsync(u => u.Rol == Roles.Administrador && u.Activo);

    public Task GuardarCambiosAsync() => db.SaveChangesAsync();
}

public interface IAnalisisRepository
{
    /// <summary>Entregas del periodo con punto y objetos. usuarioId null = de todos (solo administrador).</summary>
    Task<List<Entrega>> EntregasAsync(int? usuarioId, DateTime desde, bool incluirDemo);
    Task<List<Alerta>> AlertasAsync(int? usuarioId, DateTime desde, bool incluirDemo);
    Task<Cuarto?> PrimerCuartoAsync(int usuarioId);
    Task<List<PuntoGuardado>> PuntosAsync(int cuartoId);
    Task AgregarDemoAsync(List<Entrega> entregas, List<Alerta> alertas);
    Task<int> BorrarDemoAsync(int usuarioId);
    Task AgregarAnalisisAsync(AnalisisIA a);
    Task<AnalisisIA?> UltimoAnalisisAsync(int usuarioId);
    Task<List<AnalisisIA>> AnalisisAsync(int usuarioId, int limite);
}

public class AnalisisRepository(AppDbContext db) : IAnalisisRepository
{
    public Task<List<Entrega>> EntregasAsync(int? usuarioId, DateTime desde, bool incluirDemo) =>
        db.Entregas.AsNoTracking().Include(e => e.Punto).Include(e => e.Objetos)
            .Where(e => (usuarioId == null || e.UsuarioId == usuarioId)
                        && e.FechaInicio >= desde
                        && (incluirDemo || !e.EsDemo))
            .ToListAsync();

    public Task<List<Alerta>> AlertasAsync(int? usuarioId, DateTime desde, bool incluirDemo) =>
        db.Alertas.AsNoTracking().Include(a => a.Entrega)
            .Where(a => a.Entrega != null
                        && (usuarioId == null || a.Entrega.UsuarioId == usuarioId)
                        && a.Fecha >= desde
                        && (incluirDemo || !a.Entrega.EsDemo))
            .ToListAsync();

    public Task<Cuarto?> PrimerCuartoAsync(int usuarioId) =>
        db.Cuartos.AsNoTracking().Where(c => c.UsuarioId == usuarioId).OrderBy(c => c.Id).FirstOrDefaultAsync();

    public Task<List<PuntoGuardado>> PuntosAsync(int cuartoId) =>
        db.PuntosGuardados.AsNoTracking().Where(p => p.CuartoId == cuartoId).ToListAsync();

    public async Task AgregarDemoAsync(List<Entrega> entregas, List<Alerta> alertas)
    {
        db.Entregas.AddRange(entregas);
        await db.SaveChangesAsync();          // primero las entregas para tener su Id
        foreach (var a in alertas) a.EntregaId = a.Entrega!.Id;
        db.Alertas.AddRange(alertas);
        await db.SaveChangesAsync();
    }

    public async Task<int> BorrarDemoAsync(int usuarioId)
    {
        var ids = await db.Entregas.Where(e => e.UsuarioId == usuarioId && e.EsDemo).Select(e => e.Id).ToListAsync();
        // Las alertas no se borran en cascada (quedarían sin entrega), así que se borran antes
        await db.Alertas.Where(a => a.EntregaId != null && ids.Contains(a.EntregaId.Value)).ExecuteDeleteAsync();
        return await db.Entregas.Where(e => ids.Contains(e.Id)).ExecuteDeleteAsync();
    }

    public async Task AgregarAnalisisAsync(AnalisisIA a)
    {
        db.AnalisisIA.Add(a);
        await db.SaveChangesAsync();
    }

    public Task<AnalisisIA?> UltimoAnalisisAsync(int usuarioId) =>
        db.AnalisisIA.AsNoTracking().Where(a => a.UsuarioId == usuarioId)
            .OrderByDescending(a => a.Fecha).FirstOrDefaultAsync();

    public Task<List<AnalisisIA>> AnalisisAsync(int usuarioId, int limite) =>
        db.AnalisisIA.AsNoTracking().Where(a => a.UsuarioId == usuarioId)
            .OrderByDescending(a => a.Fecha).Take(limite).ToListAsync();
}
