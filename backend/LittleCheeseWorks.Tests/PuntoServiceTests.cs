using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Services;

namespace LittleCheeseWorks.Tests;

public class PuntoServiceTests
{
    private readonly FakeCuartos _cuartos = new();
    private readonly FakePuntos _puntos;
    private readonly PuntoService _servicio;

    public PuntoServiceTests()
    {
        _puntos = new FakePuntos(_cuartos);
        _servicio = new PuntoService(_puntos, _cuartos);
        _cuartos.Datos.Add(new Cuarto { Id = 1, UsuarioId = 1, Nombre = "Sala", AnchoM = 2, LargoM = 2 });
    }

    private static PuntoGuardarDto Dto(string nombre = "Mesa", decimal x = 1, decimal y = 1, int cuartoId = 1) =>
        new() { CuartoId = cuartoId, Nombre = nombre, X = x, Y = y };

    [Fact]
    public async Task Crear_guarda_el_punto()
    {
        var punto = await _servicio.CrearAsync(Dto(), 1);
        Assert.Equal("Mesa", punto.Nombre);
        Assert.Single(_puntos.Datos);
    }

    [Fact]
    public async Task Crear_rechaza_un_punto_fuera_del_cuarto()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Dto(x: 5), 1));
        Assert.Equal(400, ex.Codigo);
    }

    [Fact]
    public async Task Crear_rechaza_un_nombre_repetido_en_el_mismo_cuarto()
    {
        await _servicio.CrearAsync(Dto(), 1);
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Dto(nombre: "mesa"), 1));
        Assert.Equal(409, ex.Codigo);
    }

    [Fact]
    public async Task Crear_rechaza_un_cuarto_de_otro_usuario()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Dto(), usuarioId: 2));
        Assert.Equal(404, ex.Codigo);
    }

    [Fact]
    public async Task Editar_permite_conservar_el_mismo_nombre()
    {
        var punto = await _servicio.CrearAsync(Dto(), 1);
        var editado = await _servicio.EditarAsync(punto.Id, Dto(x: 0.5m), 1);
        Assert.Equal(0.5m, editado.X);
    }
}
