using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Services;

namespace LittleCheeseWorks.Tests;

public class EntregaServiceTests
{
    private readonly FakeCuartos _cuartos = new();
    private readonly FakePuntos _puntos;
    private readonly FakeEntregas _entregas = new();
    private readonly FakeAlertas _alertas;
    private readonly EntregaService _servicio;

    public EntregaServiceTests()
    {
        _puntos = new FakePuntos(_cuartos);
        _alertas = new FakeAlertas(_entregas);
        _servicio = new EntregaService(_entregas, _alertas, _cuartos, _puntos);
        _cuartos.Datos.Add(new Cuarto { Id = 1, UsuarioId = 1, Nombre = "Sala", AnchoM = 2, LargoM = 2 });
    }

    private static EntregaCrearDto Dto(decimal x = 1, decimal y = 1, int? puntoId = null) =>
        new() { CuartoId = 1, DestinoX = x, DestinoY = y, PuntoId = puntoId };

    [Fact]
    public async Task Crear_deja_la_entrega_en_ruta()
    {
        var entrega = await _servicio.CrearAsync(Dto(), 1);
        Assert.Equal(EstadosEntrega.EnRuta, entrega.Estado);
    }

    [Fact]
    public async Task Crear_rechaza_un_destino_fuera_del_cuarto()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Dto(x: 9), 1));
        Assert.Equal(400, ex.Codigo);
    }

    [Fact]
    public async Task Crear_con_punto_guardado_usa_las_coordenadas_del_punto()
    {
        _puntos.Datos.Add(new PuntoGuardado { Id = 1, CuartoId = 1, Nombre = "Mesa", X = 1.5m, Y = 0.5m });
        var entrega = await _servicio.CrearAsync(Dto(x: 0, y: 0, puntoId: 1), 1);
        Assert.Equal(1.5m, entrega.DestinoX);
        Assert.Equal(0.5m, entrega.DestinoY);
    }

    [Fact]
    public async Task Crear_cancela_la_entrega_que_seguia_en_ruta()
    {
        await _servicio.CrearAsync(Dto(), 1);
        await _servicio.CrearAsync(Dto(x: 0.5m), 1);

        Assert.Equal(EstadosEntrega.Cancelada, _entregas.Datos[0].Estado);
        Assert.NotNull(_entregas.Datos[0].FechaFin);
        Assert.Equal(EstadosEntrega.EnRuta, _entregas.Datos[1].Estado);
    }

    [Fact]
    public async Task Crear_rechaza_un_robot_que_no_existe()
    {
        _entregas.RobotExiste = false;
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CrearAsync(Dto(), 1));
        Assert.Equal(404, ex.Codigo);
    }

    [Theory]
    [InlineData(EstadosEntrega.Entregada)]
    [InlineData(EstadosEntrega.Cancelada)]
    [InlineData(EstadosEntrega.Fallida)]
    public async Task Desde_en_ruta_se_puede_terminar_y_se_guarda_la_fecha_fin(string estado)
    {
        var entrega = await _servicio.CrearAsync(Dto(), 1);
        var cambiada = await _servicio.CambiarEstadoAsync(entrega.Id, estado, 1);
        Assert.Equal(estado, cambiada.Estado);
        Assert.NotNull(cambiada.FechaFin);
    }

    [Fact]
    public async Task Una_entrega_terminada_ya_no_cambia()
    {
        var entrega = await _servicio.CrearAsync(Dto(), 1);
        await _servicio.CambiarEstadoAsync(entrega.Id, EstadosEntrega.Entregada, 1);
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.CambiarEstadoAsync(entrega.Id, EstadosEntrega.Fallida, 1));
        Assert.Equal(409, ex.Codigo);
    }

    [Fact]
    public async Task Un_estado_inventado_se_rechaza()
    {
        var entrega = await _servicio.CrearAsync(Dto(), 1);
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.CambiarEstadoAsync(entrega.Id, "Volando", 1));
        Assert.Equal(400, ex.Codigo);
    }

    [Fact]
    public async Task No_se_cambia_la_entrega_de_otro_usuario()
    {
        var entrega = await _servicio.CrearAsync(Dto(), 1);
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.CambiarEstadoAsync(entrega.Id, EstadosEntrega.Cancelada, usuarioId: 2));
        Assert.Equal(404, ex.Codigo);
    }

    [Fact]
    public async Task Los_objetos_solo_se_registran_mientras_va_en_ruta()
    {
        var entrega = await _servicio.CrearAsync(Dto(), 1);
        await _servicio.RegistrarObjetoAsync(entrega.Id, new ObjetoCrearDto { X = 1, Y = 1 }, 1);
        await _servicio.CambiarEstadoAsync(entrega.Id, EstadosEntrega.Entregada, 1);

        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.RegistrarObjetoAsync(entrega.Id, new ObjetoCrearDto { X = 1, Y = 1 }, 1));
        Assert.Equal(409, ex.Codigo);
    }

    [Fact]
    public async Task Resumen_cuenta_por_estado()
    {
        var primera = await _servicio.CrearAsync(Dto(), 1);
        await _servicio.CambiarEstadoAsync(primera.Id, EstadosEntrega.Entregada, 1);
        var segunda = await _servicio.CrearAsync(Dto(), 1);
        await _servicio.CambiarEstadoAsync(segunda.Id, EstadosEntrega.Fallida, 1);
        await _servicio.CrearAsync(Dto(), 1);

        var resumen = await _servicio.ResumenAsync(1);
        Assert.Equal(3, resumen.Total);
        Assert.Equal(1, resumen.Entregadas);
        Assert.Equal(1, resumen.Fallidas);
        Assert.Equal(1, resumen.EnRuta);
    }

    [Fact]
    public async Task Historial_rechaza_un_estado_que_no_existe()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.HistorialAsync(1, "Volando", null, 50));
        Assert.Equal(400, ex.Codigo);
    }

    [Theory]
    [InlineData(EstadosEntrega.Pendiente, EstadosEntrega.EnRuta, true)]
    [InlineData(EstadosEntrega.EnRuta, EstadosEntrega.Entregada, true)]
    [InlineData(EstadosEntrega.Entregada, EstadosEntrega.EnRuta, false)]
    [InlineData(EstadosEntrega.Cancelada, EstadosEntrega.Entregada, false)]
    public void Transiciones_permitidas(string actual, string nuevo, bool esperado) =>
        Assert.Equal(esperado, EntregaService.PuedeCambiar(actual, nuevo));
}
