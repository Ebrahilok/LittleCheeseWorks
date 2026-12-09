using System.Security.Claims;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LittleCheeseWorks.Api.Controllers;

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
