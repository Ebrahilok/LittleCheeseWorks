using System.Security.Cryptography;
using System.Text;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Repositories;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace LittleCheeseWorks.Api.Filters;

// El robot no inicia sesión con correo y contraseña: se identifica con su clave
// en el encabezado X-Robot-Key. Este filtro la revisa antes de entrar al controller
// y deja el robot en HttpContext.Items["Robot"].
public class ClaveRobotAttribute : Attribute, IAsyncActionFilter
{
    public const string Encabezado = "X-Robot-Key";

    public static string Hash(string clave) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(clave)));

    public async Task OnActionExecutionAsync(ActionExecutingContext ctx, ActionExecutionDelegate next)
    {
        var clave = ctx.HttpContext.Request.Headers[Encabezado].ToString();
        if (string.IsNullOrWhiteSpace(clave))
        {
            ctx.Result = new ObjectResult(ApiResponse<object>.Error($"Falta el encabezado {Encabezado}.")) { StatusCode = 401 };
            return;
        }
        // La clave es larga y aleatoria, por eso basta con SHA-256 (BCrypt tardaría
        // demasiado para una petición cada segundo).
        var repo = ctx.HttpContext.RequestServices.GetRequiredService<IRobotRepository>();
        var robot = await repo.ObtenerPorClaveHashAsync(Hash(clave.Trim()));
        if (robot is null)
        {
            ctx.Result = new ObjectResult(ApiResponse<object>.Error("La clave del robot no es válida o el robot está desactivado.")) { StatusCode = 401 };
            return;
        }
        ctx.HttpContext.Items["Robot"] = robot;
        await next();
    }
}
