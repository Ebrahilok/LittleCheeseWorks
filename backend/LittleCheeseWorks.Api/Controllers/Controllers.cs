using System.Security.Claims;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleCheeseWorks.Api.Controllers;

// Los controllers solo reciben la petición y regresan la respuesta HTTP.
// Las reglas viven en los services.

public abstract class BaseController : ControllerBase
{
    // Id del usuario que viene dentro del token JWT
    protected int UsuarioId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

[ApiController]
[Route("api/auth")]
[Tags("1. Autenticación")]
public class AuthController(IAuthService auth) : BaseController
{
    /// <summary>Crea una cuenta nueva con rol Operador.</summary>
    [HttpPost("registro")]
    public async Task<ActionResult<ApiResponse<UsuarioDto>>> Registro(RegistroDto dto)
    {
        var usuario = await auth.RegistrarAsync(dto);
        return StatusCode(201, ApiResponse<UsuarioDto>.Ok(usuario, "Cuenta creada."));
    }

    /// <summary>Revisa correo y contraseña y regresa el token JWT (60 minutos).</summary>
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<LoginRespuestaDto>>> Login(LoginDto dto) =>
        Ok(ApiResponse<LoginRespuestaDto>.Ok(await auth.LoginAsync(dto), "Sesión iniciada."));

    /// <summary>Datos del usuario dueño del token.</summary>
    [Authorize]
    [HttpGet("perfil")]
    public async Task<ActionResult<ApiResponse<UsuarioDto>>> Perfil() =>
        Ok(ApiResponse<UsuarioDto>.Ok(await auth.PerfilAsync(UsuarioId)));
}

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
