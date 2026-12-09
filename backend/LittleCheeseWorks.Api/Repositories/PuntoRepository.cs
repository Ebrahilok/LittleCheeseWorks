using LittleCheeseWorks.Api.Data;
using LittleCheeseWorks.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LittleCheeseWorks.Api.Repositories;

public interface IPuntoRepository
{
    Task<List<PuntoGuardado>> ListarAsync(int usuarioId, int? cuartoId);
    Task<PuntoGuardado?> ObtenerAsync(int id, int usuarioId);
    Task<bool> ExisteNombreAsync(int cuartoId, string nombre, int? excluirId = null);
    Task AgregarAsync(PuntoGuardado punto);
    Task GuardarCambiosAsync();
    Task EliminarAsync(PuntoGuardado punto);
}

public class PuntoRepository(AppDbContext db) : IPuntoRepository
{
    public Task<List<PuntoGuardado>> ListarAsync(int usuarioId, int? cuartoId) =>
        db.PuntosGuardados.AsNoTracking()
            .Where(p => p.Cuarto!.UsuarioId == usuarioId && (cuartoId == null || p.CuartoId == cuartoId))
            .OrderBy(p => p.Nombre)
            .ToListAsync();

    public Task<PuntoGuardado?> ObtenerAsync(int id, int usuarioId) =>
        db.PuntosGuardados.Include(p => p.Cuarto)
            .FirstOrDefaultAsync(p => p.Id == id && p.Cuarto!.UsuarioId == usuarioId);

    public Task<bool> ExisteNombreAsync(int cuartoId, string nombre, int? excluirId = null) =>
        db.PuntosGuardados.AnyAsync(p => p.CuartoId == cuartoId
            && p.Nombre.ToLower() == nombre.ToLower()
            && (excluirId == null || p.Id != excluirId));

    public async Task AgregarAsync(PuntoGuardado punto)
    {
        db.PuntosGuardados.Add(punto);
        await db.SaveChangesAsync();
    }

    public Task GuardarCambiosAsync() => db.SaveChangesAsync();

    public async Task EliminarAsync(PuntoGuardado punto)
    {
        db.PuntosGuardados.Remove(punto);
        await db.SaveChangesAsync();
    }
}
