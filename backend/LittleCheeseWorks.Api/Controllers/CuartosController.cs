using System.Security.Claims;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleCheeseWorks.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/cuartos")]
[Tags("2. Cuartos")]
public class CuartosController(ICuartoService servicio) : BaseController
{
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<CuartoDto>>>> Listar() =>
        Ok(ApiResponse<List<CuartoDto>>.Ok(await servicio.ListarAsync(UsuarioId)));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<CuartoDto>>> Obtener(int id) =>
        Ok(ApiResponse<CuartoDto>.Ok(await servicio.ObtenerAsync(id, UsuarioId)));

    [HttpPost]
    public async Task<ActionResult<ApiResponse<CuartoDto>>> Crear(CuartoGuardarDto dto)
    {
        var cuarto = await servicio.CrearAsync(dto, UsuarioId);
        return CreatedAtAction(nameof(Obtener), new { id = cuarto.Id },
            ApiResponse<CuartoDto>.Ok(cuarto, "Cuarto creado."));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ApiResponse<CuartoDto>>> Editar(int id, CuartoGuardarDto dto) =>
        Ok(ApiResponse<CuartoDto>.Ok(await servicio.EditarAsync(id, dto, UsuarioId), "Cuarto actualizado."));

    [HttpDelete("{id:int}")]
    public async Task<ActionResult<ApiResponse<object>>> Eliminar(int id)
    {
        await servicio.EliminarAsync(id, UsuarioId);
        return Ok(ApiResponse<object>.Ok(new { id }, "Cuarto eliminado junto con sus puntos."));
    }
}
