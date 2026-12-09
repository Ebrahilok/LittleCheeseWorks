using LittleCheeseWorks.Api.Data;
using LittleCheeseWorks.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace LittleCheeseWorks.Api.Repositories;

public interface ICuartoRepository
{
    Task<List<Cuarto>> ListarPorUsuarioAsync(int usuarioId);
    Task<Cuarto?> ObtenerAsync(int id, int usuarioId);
    Task AgregarAsync(Cuarto cuarto);
    Task GuardarCambiosAsync();
    Task EliminarAsync(Cuarto cuarto);
}

public class CuartoRepository(AppDbContext db) : ICuartoRepository
{
    // Siempre se filtra por el usuario del token: nadie ve cuartos de otra persona
    public Task<List<Cuarto>> ListarPorUsuarioAsync(int usuarioId) =>
        db.Cuartos.Include(c => c.Puntos)
            .Where(c => c.UsuarioId == usuarioId)
            .OrderBy(c => c.Nombre)
            .ToListAsync();

    public Task<Cuarto?> ObtenerAsync(int id, int usuarioId) =>
        db.Cuartos.Include(c => c.Puntos)
            .FirstOrDefaultAsync(c => c.Id == id && c.UsuarioId == usuarioId);

    public async Task AgregarAsync(Cuarto cuarto)
    {
        db.Cuartos.Add(cuarto);
        await db.SaveChangesAsync();
    }

    public Task GuardarCambiosAsync() => db.SaveChangesAsync();

    public async Task EliminarAsync(Cuarto cuarto)
    {
        db.Cuartos.Remove(cuarto);
        await db.SaveChangesAsync();
    }
}
