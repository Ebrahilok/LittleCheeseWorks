using System.Security.Claims;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleCheeseWorks.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/alertas")]
[Tags("5. Alertas")]
public class AlertasController(IAlertaService servicio) : BaseController
{
    /// <summary>Alertas de las entregas del usuario, las más nuevas primero.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<AlertaDto>>>> Listar(
        [FromQuery] bool soloPendientes = false, [FromQuery] int limite = 100) =>
        Ok(ApiResponse<List<AlertaDto>>.Ok(await servicio.ListarAsync(UsuarioId, soloPendientes, limite)));

    /// <summary>Guarda una alerta que mandó el robot durante una entrega.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<AlertaDto>>> Crear(AlertaCrearDto dto) =>
        StatusCode(201, ApiResponse<AlertaDto>.Ok(await servicio.CrearAsync(dto, UsuarioId), "Alerta guardada."));

    /// <summary>Marca una alerta como atendida.</summary>
    [HttpPatch("{id:int}/atender")]
    public async Task<ActionResult<ApiResponse<AlertaDto>>> Atender(int id) =>
        Ok(ApiResponse<AlertaDto>.Ok(await servicio.AtenderAsync(id, UsuarioId), "Alerta atendida."));

    /// <summary>Marca como atendidas todas las alertas pendientes.</summary>
    [HttpPatch("atender-todas")]
    public async Task<ActionResult<ApiResponse<object>>> AtenderTodas()
    {
        var total = await servicio.AtenderTodasAsync(UsuarioId);
        return Ok(ApiResponse<object>.Ok(new { total }, $"{total} alertas atendidas."));
    }
}
