using System.Security.Claims;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleCheeseWorks.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/puntos")]
[Tags("3. Puntos guardados")]
public class PuntosController(IPuntoService servicio) : BaseController
{
    /// <summary>Lista los puntos del usuario. Se puede filtrar por cuarto.</summary>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<PuntoDto>>>> Listar([FromQuery] int? cuartoId) =>
        Ok(ApiResponse<List<PuntoDto>>.Ok(await servicio.ListarAsync(UsuarioId, cuartoId)));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<PuntoDto>>> Obtener(int id) =>
        Ok(ApiResponse<PuntoDto>.Ok(await servicio.ObtenerAsync(id, UsuarioId)));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<PuntoDto>>> Crear(PuntoGuardarDto dto)
    {
        var punto = await servicio.CrearAsync(dto, UsuarioId);
        return CreatedAtAction(nameof(Obtener), new { id = punto.Id },
            ApiResponse<PuntoDto>.Ok(punto, "Punto guardado."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<PuntoDto>>> Editar(int id, PuntoGuardarDto dto) =>
        Ok(ApiResponse<PuntoDto>.Ok(await servicio.EditarAsync(id, dto, UsuarioId), "Punto actualizado."));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> Eliminar(int id)
    {
        await servicio.EliminarAsync(id, UsuarioId);
        return Ok(ApiResponse<object>.Ok(new { id }, "Punto eliminado."));
    }
}
