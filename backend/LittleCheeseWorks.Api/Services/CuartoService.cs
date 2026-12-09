using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Repositories;

namespace LittleCheeseWorks.Api.Services;

public interface ICuartoService
{
    Task<List<CuartoDto>> ListarAsync(int usuarioId);
    Task<CuartoDto> ObtenerAsync(int id, int usuarioId);
    Task<CuartoDto> CrearAsync(CuartoGuardarDto dto, int usuarioId);
    Task<CuartoDto> EditarAsync(int id, CuartoGuardarDto dto, int usuarioId);
    Task EliminarAsync(int id, int usuarioId);
}

public class CuartoService(ICuartoRepository cuartos) : ICuartoService
{
    public async Task<List<CuartoDto>> ListarAsync(int usuarioId) =>
        (await cuartos.ListarPorUsuarioAsync(usuarioId)).Select(ADto).ToList();

    public async Task<CuartoDto> ObtenerAsync(int id, int usuarioId) =>
        ADto(await BuscarAsync(id, usuarioId));

    public async Task<CuartoDto> CrearAsync(CuartoGuardarDto dto, int usuarioId)
    {
        ValidarBase(dto);
        var cuarto = new Cuarto { UsuarioId = usuarioId };
        Copiar(dto, cuarto);
        await cuartos.AgregarAsync(cuarto);
        return ADto(cuarto);
    }

    public async Task<CuartoDto> EditarAsync(int id, CuartoGuardarDto dto, int usuarioId)
    {
        ValidarBase(dto);
        var cuarto = await BuscarAsync(id, usuarioId);

        // Si el cuarto se hace más chico, ningún punto guardado puede quedar afuera
        var fuera = cuarto.Puntos.Where(p => p.X > dto.AnchoM || p.Y > dto.LargoM).Select(p => p.Nombre).ToList();
        if (fuera.Count > 0)
            throw ReglaNegocioException.Invalido(
                $"Con esas medidas quedarían fuera del cuarto los puntos: {string.Join(", ", fuera)}.");

        Copiar(dto, cuarto);
        await cuartos.GuardarCambiosAsync();
        return ADto(cuarto);
    }

    public async Task EliminarAsync(int id, int usuarioId) =>
        await cuartos.EliminarAsync(await BuscarAsync(id, usuarioId));

    private async Task<Cuarto> BuscarAsync(int id, int usuarioId) =>
        await cuartos.ObtenerAsync(id, usuarioId) ?? throw ReglaNegocioException.NoEncontrado("El cuarto");

    // La base del robot tiene que estar dentro del cuarto
    private static void ValidarBase(CuartoGuardarDto dto)
    {
        if (dto.BaseX > dto.AnchoM || dto.BaseY > dto.LargoM)
            throw ReglaNegocioException.Invalido("La base del robot tiene que quedar dentro del cuarto.");
    }

    private static void Copiar(CuartoGuardarDto dto, Cuarto c)
    {
        c.Nombre = dto.Nombre.Trim();
        c.AnchoM = dto.AnchoM;
        c.LargoM = dto.LargoM;
        c.BaseX = dto.BaseX;
        c.BaseY = dto.BaseY;
    }

    private static CuartoDto ADto(Cuarto c) =>
        new(c.Id, c.Nombre, c.AnchoM, c.LargoM, c.BaseX, c.BaseY, c.Puntos.Count);
}
