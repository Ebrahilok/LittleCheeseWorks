using LittleCheeseWorks.Api.Data;
using LittleCheeseWorks.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LittleCheeseWorks.Api.Repositories;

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
