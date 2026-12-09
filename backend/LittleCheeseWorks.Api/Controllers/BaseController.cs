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
