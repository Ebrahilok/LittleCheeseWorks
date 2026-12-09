using System.Security.Claims;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleCheeseWorks.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/entregas")]
[Tags("4. Entregas e historial")]
public class EntregasController(IEntregaService servicio) : BaseController
{
    /// <summary>Historial de entregas del usuario, de la más reciente a la más vieja.</summary>
    /// <param name="estado">Opcional: Pendiente, EnRuta, Entregada, Cancelada o Fallida.</param>
    /// <param name="dias">Opcional: solo las de los últimos N días.</param>
    /// <param name="limite">Cuántas regresar (1 a 200, por defecto 50).</param>
    [HttpGet]
    public async Task<ActionResult<ApiResponse<List<EntregaDto>>>> Historial(
        [FromQuery] string? estado, [FromQuery] int? dias, [FromQuery] int limite = 50) =>
        Ok(ApiResponse<List<EntregaDto>>.Ok(await servicio.HistorialAsync(UsuarioId, estado, dias, limite)));

    /// <summary>Totales por estado y tiempo promedio de las entregas terminadas.</summary>
    [HttpGet("resumen")]
    public async Task<ActionResult<ApiResponse<ResumenEntregasDto>>> Resumen() =>
        Ok(ApiResponse<ResumenEntregasDto>.Ok(await servicio.ResumenAsync(UsuarioId)));

    /// <summary>Una entrega con los objetos que encontró y sus alertas.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<EntregaDetalleDto>>> Obtener(int id) =>
        Ok(ApiResponse<EntregaDetalleDto>.Ok(await servicio.ObtenerAsync(id, UsuarioId)));

    /// <summary>Registra que el robot salió hacia un destino. Si había otra entrega en ruta se cancela.</summary>
    [HttpPost]
    public async Task<ActionResult<ApiResponse<EntregaDto>>> Crear(EntregaCrearDto dto)
    {
        var entrega = await servicio.CrearAsync(dto, UsuarioId);
        return CreatedAtAction(nameof(Obtener), new { id = entrega.Id },
            ApiResponse<EntregaDto>.Ok(entrega, "Entrega registrada."));
    }

    /// <summary>Cambia el estado: Entregada, Cancelada o Fallida (desde EnRuta).</summary>
    [HttpPatch("{id:int}/estado")]
    public async Task<ActionResult<ApiResponse<EntregaDto>>> CambiarEstado(int id, EntregaEstadoDto dto) =>
        Ok(ApiResponse<EntregaDto>.Ok(await servicio.CambiarEstadoAsync(id, dto.Estado, UsuarioId), "Estado actualizado."));

    /// <summary>Guarda un objeto que el robot encontró durante la entrega.</summary>
    [HttpPost("{id:int}/objetos")]
    public async Task<ActionResult<ApiResponse<ObjetoDto>>> RegistrarObjeto(int id, ObjetoCrearDto dto) =>
        StatusCode(201, ApiResponse<ObjetoDto>.Ok(await servicio.RegistrarObjetoAsync(id, dto, UsuarioId), "Objeto registrado."));
}
