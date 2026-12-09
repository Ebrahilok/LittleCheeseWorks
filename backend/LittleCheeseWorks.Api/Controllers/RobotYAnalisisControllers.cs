using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Filters;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleCheeseWorks.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/robots")]
[Tags("6. Robots (robot conectado)")]
public class RobotsController(IRobotService servicio) : BaseController
{
    /// <summary>Robots con su última lectura y si están en línea (mandaron algo en los últimos 10 s).</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<RobotDto>>>> Listar([FromQuery] bool soloActivos = true) =>
        Ok(ApiResponse<List<RobotDto>>.Ok(await servicio.ListarAsync(soloActivos)));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<RobotDto>>> Obtener(int id) =>
        Ok(ApiResponse<RobotDto>.Ok(await servicio.ObtenerAsync(id)));

    /// <summary>Lecturas del robot en los últimos N minutos (para dibujar su recorrido).</summary>
    [HttpGet("{id:int}/telemetria")]
    public async Task<ActionResult<ApiResponse<List<TelemetriaDto>>>> Telemetria(
        int id, [FromQuery] int minutos = 10, [FromQuery] int limite = 1000) =>
        Ok(ApiResponse<List<TelemetriaDto>>.Ok(await servicio.TelemetriaAsync(id, minutos, limite)));

    /// <summary>Registra un robot nuevo. Solo administrador (RF-13).</summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpPost]
    public async Task<ActionResult<ApiResponse<RobotDto>>> Crear(RobotGuardarDto dto)
    {
        var r = await servicio.CrearAsync(dto);
        return CreatedAtAction(nameof(Obtener), new { id = r.Id }, ApiResponse<RobotDto>.Ok(r, "Robot registrado."));
    }

    /// <summary>Edita nombre, versión, IP o si está activo. Solo administrador (RF-13).</summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<RobotDto>>> Editar(int id, RobotGuardarDto dto) =>
        Ok(ApiResponse<RobotDto>.Ok(await servicio.EditarAsync(id, dto), "Robot actualizado."));

    /// <summary>Genera la clave con la que el robot se conecta a la API. La anterior deja de servir.</summary>
    [Authorize(Roles = Roles.Administrador)]
    [HttpPost("{id:int}/clave")]
    public async Task<ActionResult<ApiResponse<RobotClaveDto>>> GenerarClave(int id) =>
        Ok(ApiResponse<RobotClaveDto>.Ok(await servicio.GenerarClaveAsync(id), "Clave generada."));
}

/// <summary>Lo que llama el propio robot (ESP32). No usa JWT: usa su clave en X-Robot-Key.</summary>
[ApiController]
[AllowAnonymous]
[ClaveRobot]
[Route("api/dispositivo")]
[Tags("7. Dispositivo (lo llama el robot)")]
public class DispositivoController(IRobotService servicio) : ControllerBase
{
    private Robot Robot => (Robot)HttpContext.Items["Robot"]!;

    /// <summary>El robot manda su estado. La API lo guarda y lo reenvía en tiempo real por /hubs/robots.</summary>
    [HttpPost("telemetria")]
    public async Task<ActionResult<ApiResponse<TelemetriaDto>>> Telemetria(TelemetriaEntradaDto dto) =>
        Ok(ApiResponse<TelemetriaDto>.Ok(await servicio.RecibirTelemetriaAsync(
            Robot, dto, HttpContext.Connection.RemoteIpAddress?.MapToIPv4().ToString()), "Lectura guardada."));

    /// <summary>El robot avisa una falla (OBSTACLE_TIMEOUT, LOW_BATTERY...). Se liga a su entrega en ruta.</summary>
    [HttpPost("eventos")]
    public async Task<ActionResult<ApiResponse<EventoRobotRespuestaDto>>> Evento(EventoRobotDto dto)
    {
        var r = await servicio.RecibirEventoAsync(Robot, dto);
        return Ok(ApiResponse<EventoRobotRespuestaDto>.Ok(r, r.Motivo));
    }
}

[ApiController]
[Authorize(Roles = Roles.Administrador)]
[Route("api/admin/usuarios")]
[Tags("8. Administración")]
public class AdminController(IAdminService servicio) : BaseController
{
    /// <summary>Todos los usuarios con cuántas entregas tienen.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<UsuarioAdminDto>>>> Listar() =>
        Ok(ApiResponse<List<UsuarioAdminDto>>.Ok(await servicio.UsuariosAsync()));

    /// <summary>Cambia el rol (Operador o Administrador). Siempre queda al menos un administrador.</summary>
    [HttpPatch("{id:int}/rol")]
    public async Task<ActionResult<ApiResponse<UsuarioAdminDto>>> CambiarRol(int id, CambiarRolDto dto) =>
        Ok(ApiResponse<UsuarioAdminDto>.Ok(await servicio.CambiarRolAsync(id, dto.Rol, UsuarioId), "Rol actualizado."));

    /// <summary>Activa o desactiva una cuenta. Una cuenta desactivada ya no puede iniciar sesión.</summary>
    [HttpPatch("{id:int}/activo")]
    public async Task<ActionResult<ApiResponse<UsuarioAdminDto>>> CambiarActivo(int id, CambiarActivoDto dto) =>
        Ok(ApiResponse<UsuarioAdminDto>.Ok(await servicio.CambiarActivoAsync(id, dto.Activo, UsuarioId),
            dto.Activo ? "Cuenta activada." : "Cuenta desactivada."));
}

[ApiController]
[Authorize]
[Route("api/analisis")]
[Tags("9. Análisis de datos con IA")]
public class AnalisisController(IAnalisisService servicio) : BaseController
{
    private bool EsAdmin => User.IsInRole(Roles.Administrador);

    /// <summary>Métricas calculadas sin IA: éxito, tiempos, horas, destinos, alertas, zonas y telemetría.</summary>
    /// <param name="dias">Periodo hacia atrás (1 a 365, por defecto 30).</param>
    /// <param name="global">Solo administrador: datos de todos los usuarios.</param>
    /// <param name="incluirDemo">Incluir datos de demostración (por defecto sí).</param>
    [HttpGet("metricas")]
    public async Task<ActionResult<ApiResponse<MetricasDto>>> Metricas(
        [FromQuery] int dias = 30, [FromQuery] bool global = false, [FromQuery] bool incluirDemo = true) =>
        Ok(ApiResponse<MetricasDto>.Ok(await servicio.MetricasAsync(UsuarioId, dias, global && EsAdmin, incluirDemo)));

    /// <summary>Manda las métricas a Claude y regresa un reporte con hallazgos y recomendaciones. Se guarda.</summary>
    [HttpPost("ia")]
    public async Task<ActionResult<ApiResponse<AnalisisIADto>>> GenerarIA(
        [FromQuery] int dias = 30, [FromQuery] bool global = false, [FromQuery] bool incluirDemo = true) =>
        StatusCode(201, ApiResponse<AnalisisIADto>.Ok(
            await servicio.GenerarIAAsync(UsuarioId, dias, global && EsAdmin, incluirDemo), "Análisis generado."));

    /// <summary>El último análisis generado, con las métricas que se usaron (no vuelve a llamar a la IA).</summary>
    [HttpGet("ia/ultimo")]
    public async Task<ActionResult<ApiResponse<AnalisisIADto?>>> Ultimo()
    {
        var a = await servicio.UltimoAsync(UsuarioId);
        return Ok(ApiResponse<AnalisisIADto?>.Ok(a, a is null ? "Todavía no hay análisis." : "Último análisis."));
    }

    /// <summary>Análisis anteriores, sin las métricas.</summary>
    [HttpGet("ia")]
    public async Task<ActionResult<ApiResponse<List<AnalisisIADto>>>> Historial([FromQuery] int limite = 10) =>
        Ok(ApiResponse<List<AnalisisIADto>>.Ok(await servicio.HistorialAsync(UsuarioId, limite)));

    /// <summary>Genera viajes de demostración en tu primer cuarto (quedan marcados como demo).</summary>
    [HttpPost("datos-demo")]
    public async Task<ActionResult<ApiResponse<DatosDemoDto>>> CrearDemo([FromQuery] int dias = 21, [FromQuery] int? semilla = null) =>
        StatusCode(201, ApiResponse<DatosDemoDto>.Ok(await servicio.CrearDemoAsync(UsuarioId, dias, semilla), "Datos de demostración creados."));

    /// <summary>Borra todas tus entregas de demostración y sus alertas.</summary>
    [HttpDelete("datos-demo")]
    public async Task<ActionResult<ApiResponse<object>>> BorrarDemo()
    {
        var total = await servicio.BorrarDemoAsync(UsuarioId);
        return Ok(ApiResponse<object>.Ok(new { total }, $"{total} entregas de demostración borradas."));
    }
}
