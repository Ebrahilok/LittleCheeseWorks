using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Services;

namespace LittleCheeseWorks.Tests;

public class AlertaServiceTests
{
    private readonly FakeEntregas _entregas = new();
    private readonly FakeAlertas _alertas;
    private readonly AlertaService _servicio;

    public AlertaServiceTests()
    {
        _alertas = new FakeAlertas(_entregas);
        _servicio = new AlertaService(_alertas, _entregas);
        _entregas.Datos.Add(new Entrega { Id = 1, UsuarioId = 1, RobotId = 1, Estado = EstadosEntrega.EnRuta });
    }

    [Fact]
    public async Task Crear_pone_la_descripcion_conocida_y_el_codigo_en_mayusculas()
    {
        var alerta = await _servicio.CrearAsync(new AlertaCrearDto { EntregaId = 1, Codigo = " obstacle_timeout " }, 1);
        Assert.Equal("OBSTACLE_TIMEOUT", alerta.Codigo);
        Assert.Equal("Obstáculo en el camino por más de 30 segundos.", alerta.Descripcion);
        Assert.False(alerta.Atendida);
    }

    [Fact]
    public async Task Crear_respeta_la_descripcion_que_manda_el_robot()
    {
        var alerta = await _servicio.CrearAsync(
            new AlertaCrearDto { EntregaId = 1, Codigo = "OBSTACLE_TIMEOUT", Descripcion = "Queda 10 %" }, 1);
        Assert.Equal("Queda 10 %", alerta.Descripcion);
    }

    [Fact]
    public async Task Crear_con_un_codigo_nuevo_arma_una_descripcion_generica()
    {
        var alerta = await _servicio.CrearAsync(new AlertaCrearDto { EntregaId = 1, Codigo = "motor_atorado" }, 1);
        Assert.Contains("MOTOR_ATORADO", alerta.Descripcion);
    }

    [Fact]
    public async Task Crear_rechaza_una_entrega_de_otro_usuario()
    {
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.CrearAsync(new AlertaCrearDto { EntregaId = 1, Codigo = "OBSTACLE_TIMEOUT" }, usuarioId: 2));
        Assert.Equal(404, ex.Codigo);
    }

    [Fact]
    public async Task Atender_todas_regresa_cuantas_estaban_pendientes()
    {
        await _servicio.CrearAsync(new AlertaCrearDto { EntregaId = 1, Codigo = "OBSTACLE_TIMEOUT" }, 1);
        await _servicio.CrearAsync(new AlertaCrearDto { EntregaId = 1, Codigo = "CONNECTION_LOST" }, 1);
        await _servicio.AtenderAsync(1, 1);

        Assert.Equal(1, await _servicio.AtenderTodasAsync(1));
        Assert.Empty(await _servicio.ListarAsync(1, soloPendientes: true, limite: 100));
    }
}
