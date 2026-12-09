using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Repositories;
using Microsoft.IdentityModel.Tokens;

namespace LittleCheeseWorks.Api.Services;

public interface ITokenService
{
    (string token, DateTime expira) GenerarToken(Usuario usuario);
}

public class TokenService(IConfiguration config) : ITokenService
{
    public (string token, DateTime expira) GenerarToken(Usuario usuario)
    {
        var jwt = config.GetSection("Jwt");
        var llave = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt["Secret"]!));
        var expira = DateTime.UtcNow.AddMinutes(jwt.GetValue("MinutosVigencia", 60));

        // El token lleva el id y el rol; con eso los services filtran los datos de cada usuario
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Email, usuario.Email),
            new Claim(ClaimTypes.Name, usuario.Nombre),
            new Claim(ClaimTypes.Role, usuario.Rol)
        };

        var token = new JwtSecurityToken(
            issuer: jwt["Issuer"],
            audience: jwt["Audience"],
            claims: claims,
            expires: expira,
            signingCredentials: new SigningCredentials(llave, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expira);
    }
}
