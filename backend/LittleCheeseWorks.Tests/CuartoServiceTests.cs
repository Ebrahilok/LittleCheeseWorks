using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Services;

namespace LittleCheeseWorks.Tests;

public class CuartoServiceTests
{
    private readonly FakeCuartos _repo = new();
    private readonly CuartoService _servicio;
    public CuartoServiceTests() => _servicio = new CuartoService(_repo);

    private static CuartoGuardarDto Dto(decimal ancho = 2, decimal largo = 2, decimal baseX = 0, decimal baseY = 0) =>
        new() { Nombre = "  Sala  ", AnchoM = ancho, LargoM = largo, BaseX = baseX, BaseY = baseY };

    [Fact]
    public async Task Crear_guarda_el_cuarto_del_usuario_y_limpia_el_nombre()
    {
        var creado = await _servicio.CrearAsync(Dto(), usuarioId: 7);
        Assert.Equal("Sala", creado.Nombre);
        Assert.Equal(7, _repo.Datos.Single().UsuarioId);
    }

    [Fact]
    public async Task Crear_rechaza_una_base_fuera_del_cuarto()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Dto(baseX: 3), 1));
        Assert.Equal(400, ex.Codigo);
    }

    [Fact]
    public async Task Obtener_no_deja_ver_el_cuarto_de_otro_usuario()
    {
        var creado = await _servicio.CrearAsync(Dto(), usuarioId: 1);
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.ObtenerAsync(creado.Id, usuarioId: 2));
        Assert.Equal(404, ex.Codigo);
    }

    [Fact]
    public async Task Editar_rechaza_medidas_que_dejan_puntos_afuera()
    {
        var creado = await _servicio.CrearAsync(Dto(ancho: 4, largo: 4), 1);
        _repo.Datos[0].Puntos.Add(new PuntoGuardado { Nombre = "Mesa", X = 3, Y = 1 });

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.EditarAsync(creado.Id, Dto(ancho: 2, largo: 4), 1));
        Assert.Equal(400, ex.Codigo);
        Assert.Contains("Mesa", ex.Message);
    }

    [Fact]
    public async Task Eliminar_quita_el_cuarto()
    {
        var creado = await _servicio.CrearAsync(Dto(), 1);
        await _servicio.EliminarAsync(creado.Id, 1);
        Assert.Empty(_repo.Datos);
    }
}
