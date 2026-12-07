using LittleCheeseWorks.Api.Data;
using LittleCheeseWorks.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LittleCheeseWorks.Api.Repositories;

// Semana 4: entregas, objetos detectados y alertas.
// Igual que en cuartos y puntos, todo se filtra por el usuario del token.

public interface IEntregaRepository
{
    Task<List<Entrega>> ListarAsync(int usuarioId, string? estado, DateTime? desde, int limite);
    Task<Entrega?> ObtenerAsync(int id, int usuarioId);
    Task<Entrega?> ObtenerDetalleAsync(int id, int usuarioId);
    Task<List<Entrega>> ActivasAsync(int usuarioId);
    Task<List<Entrega>> TodasAsync(int usuarioId);
    Task<bool> ExisteRobotAsync(int robotId);
    Task AgregarAsync(Entrega entrega);
    Task AgregarObjetoAsync(ObjetoDetectado objeto);
    Task GuardarCambiosAsync();
}

public class EntregaRepository(AppDbContext db) : IEntregaRepository
{
    private IQueryable<Entrega> ConDatos() =>
        db.Entregas.Include(e => e.Robot).Include(e => e.Punto).Include(e => e.Objetos);

    public Task<List<Entrega>> ListarAsync(int usuarioId, string? estado, DateTime? desde, int limite) =>
        ConDatos().AsNoTracking()
            .Where(e => e.UsuarioId == usuarioId
                        && (estado == null || e.Estado == estado)
                        && (desde == null || e.FechaInicio >= desde))
            .OrderByDescending(e => e.FechaInicio)
            .Take(limite)
            .ToListAsync();

    public Task<Entrega?> ObtenerAsync(int id, int usuarioId) =>
        ConDatos().FirstOrDefaultAsync(e => e.Id == id && e.UsuarioId == usuarioId);

    public Task<Entrega?> ObtenerDetalleAsync(int id, int usuarioId) =>
        ConDatos().AsNoTracking().FirstOrDefaultAsync(e => e.Id == id && e.UsuarioId == usuarioId);

    // Las que siguen abiertas (Pendiente o EnRuta)
    public Task<List<Entrega>> ActivasAsync(int usuarioId) =>
        db.Entregas.Where(e => e.UsuarioId == usuarioId
                               && (e.Estado == EstadosEntrega.Pendiente || e.Estado == EstadosEntrega.EnRuta))
            .ToListAsync();

    public Task<List<Entrega>> TodasAsync(int usuarioId) =>
        db.Entregas.AsNoTracking().Where(e => e.UsuarioId == usuarioId).ToListAsync();

    public Task<bool> ExisteRobotAsync(int robotId) =>
        db.Robots.AnyAsync(r => r.Id == robotId && r.Activo);

    public async Task AgregarAsync(Entrega entrega)
    {
        db.Entregas.Add(entrega);
        await db.SaveChangesAsync();
    }

    public async Task AgregarObjetoAsync(ObjetoDetectado objeto)
    {
        db.ObjetosDetectados.Add(objeto);
        await db.SaveChangesAsync();
    }

    public Task GuardarCambiosAsync() => db.SaveChangesAsync();
}

public interface IAlertaRepository
{
    Task<List<Alerta>> ListarAsync(int usuarioId, bool soloPendientes, int limite);
    Task<Alerta?> ObtenerAsync(int id, int usuarioId);
    Task<List<Alerta>> PendientesAsync(int usuarioId);
    Task<Dictionary<int, int>> ContarPorEntregaAsync(IEnumerable<int> entregaIds);
    Task<List<Alerta>> ListarPorEntregaAsync(int entregaId);
    Task AgregarAsync(Alerta alerta);
    Task GuardarCambiosAsync();
}

public class AlertaRepository(AppDbContext db) : IAlertaRepository
{
    // La tabla Alertas no tiene usuario: se sabe de quién es por la entrega
    private IQueryable<Alerta> DelUsuario(int usuarioId) =>
        db.Alertas.Where(a => a.Entrega != null && a.Entrega.UsuarioId == usuarioId);

    public Task<List<Alerta>> ListarAsync(int usuarioId, bool soloPendientes, int limite) =>
        DelUsuario(usuarioId).AsNoTracking()
            .Where(a => !soloPendientes || !a.Atendida)
            .OrderByDescending(a => a.Fecha)
            .Take(limite)
            .ToListAsync();

    public Task<Alerta?> ObtenerAsync(int id, int usuarioId) =>
        DelUsuario(usuarioId).FirstOrDefaultAsync(a => a.Id == id);

    public Task<List<Alerta>> PendientesAsync(int usuarioId) =>
        DelUsuario(usuarioId).Where(a => !a.Atendida).ToListAsync();

    public async Task<Dictionary<int, int>> ContarPorEntregaAsync(IEnumerable<int> entregaIds)
    {
        var ids = entregaIds.ToList();
        return await db.Alertas.Where(a => a.EntregaId != null && ids.Contains(a.EntregaId.Value))
            .GroupBy(a => a.EntregaId!.Value)
            .Select(g => new { g.Key, Total = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Total);
    }

    public Task<List<Alerta>> ListarPorEntregaAsync(int entregaId) =>
        db.Alertas.AsNoTracking().Where(a => a.EntregaId == entregaId).OrderBy(a => a.Fecha).ToListAsync();

    public async Task AgregarAsync(Alerta alerta)
    {
        db.Alertas.Add(alerta);
        await db.SaveChangesAsync();
    }

    public Task GuardarCambiosAsync() => db.SaveChangesAsync();
}
