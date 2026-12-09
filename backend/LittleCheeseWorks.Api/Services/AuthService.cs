using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Repositories;
using Microsoft.IdentityModel.Tokens;

namespace LittleCheeseWorks.Api.Services;

public interface IAuthService
{
    Task<UsuarioDto> RegistrarAsync(RegistroDto dto);
    Task<LoginRespuestaDto> LoginAsync(LoginDto dto);
    Task<UsuarioDto> PerfilAsync(int usuarioId);
}

public class AuthService(IUsuarioRepository usuarios, ITokenService tokens, IConfiguration config) : IAuthService
{
    public async Task<UsuarioDto> RegistrarAsync(RegistroDto dto)
    {
        var email = dto.Email.Trim().ToLowerInvariant();
        if (await usuarios.ExisteEmailAsync(email))
            throw ReglaNegocioException.Conflicto("Ya existe una cuenta con ese correo.");

        // RF-02: toda cuenta nueva es Operador; solo un administrador puede cambiarlo.
        // La única excepción es el primer administrador, configurado en Admin:CorreoInicial.
        var correoAdmin = config["Admin:CorreoInicial"]?.Trim().ToLowerInvariant();
        var usuario = new Usuario
        {
            Nombre = dto.Nombre.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
            Rol = email == correoAdmin ? Roles.Administrador : Roles.Operador
        };
        await usuarios.AgregarAsync(usuario);
        return AUsuarioDto(usuario);
    }

    public async Task<LoginRespuestaDto> LoginAsync(LoginDto dto)
    {
        var usuario = await usuarios.ObtenerPorEmailAsync(dto.Email.Trim().ToLowerInvariant());

        // Mismo mensaje si falla el correo o la contraseña, para no dar pistas
        if (usuario is null || !BCrypt.Net.BCrypt.Verify(dto.Password, usuario.PasswordHash))
            throw new ReglaNegocioException(401, "Correo o contraseña incorrectos.");
        if (!usuario.Activo)
            throw new ReglaNegocioException(403, "La cuenta está desactivada.");

        var (token, expira) = tokens.GenerarToken(usuario);
        return new LoginRespuestaDto(token, expira, AUsuarioDto(usuario));
    }

    public async Task<UsuarioDto> PerfilAsync(int usuarioId)
    {
        var usuario = await usuarios.ObtenerPorIdAsync(usuarioId)
                      ?? throw ReglaNegocioException.NoEncontrado("El usuario");
        return AUsuarioDto(usuario);
    }

    private static UsuarioDto AUsuarioDto(Usuario u) => new(u.Id, u.Nombre, u.Email, u.Rol, u.FechaCreacion);
}
