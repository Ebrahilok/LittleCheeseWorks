using LittleCheeseWorks.Api.Dtos;
using LittleCheeseWorks.Api.Middleware;
using LittleCheeseWorks.Api.Models;
using LittleCheeseWorks.Api.Services;
using Microsoft.Extensions.Configuration;

namespace LittleCheeseWorks.Tests;

public class AuthServiceTests
{
    private readonly FakeUsuarios _repo = new();
    private readonly AuthService _servicio;
    public AuthServiceTests() => _servicio = Crear(null);

    // Admin:CorreoInicial es el único correo que se registra como administrador
    private AuthService Crear(string? correoAdmin) => new(_repo, new FakeTokens(),
        new ConfigurationBuilder().AddInMemoryCollection(
            correoAdmin is null ? [] : new Dictionary<string, string?> { ["Admin:CorreoInicial"] = correoAdmin }).Build());

    private static RegistroDto Registro(string email = "Ana@Correo.com") =>
        new() { Nombre = " Ana ", Email = email, Password = "secreta123" };

    [Fact]
    public async Task Registrar_crea_un_operador_con_la_contrasena_cifrada()
    {
        var usuario = await _servicio.RegistrarAsync(Registro());
        Assert.Equal(Roles.Operador, usuario.Rol);
        Assert.Equal("ana@correo.com", usuario.Email);
        Assert.Equal("Ana", usuario.Nombre);
        Assert.NotEqual("secreta123", _repo.Datos.Single().PasswordHash);
    }

    [Fact]
    public async Task Registrar_con_el_correo_inicial_crea_un_administrador()
    {
        var usuario = await Crear(" Ana@Correo.com ").RegistrarAsync(Registro());
        Assert.Equal(Roles.Administrador, usuario.Rol);
    }

    [Fact]
    public async Task Registrar_con_otro_correo_sigue_siendo_operador_aunque_haya_correo_inicial()
    {
        var usuario = await Crear("jefe@correo.com").RegistrarAsync(Registro());
        Assert.Equal(Roles.Operador, usuario.Rol);
    }

    [Fact]
    public async Task Registrar_rechaza_un_correo_repetido_aunque_cambien_las_mayusculas()
    {
        await _servicio.RegistrarAsync(Registro("ana@correo.com"));
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() => _servicio.RegistrarAsync(Registro("ANA@correo.com")));
        Assert.Equal(409, ex.Codigo);
    }

    [Fact]
    public async Task Login_con_datos_correctos_regresa_el_token()
    {
        await _servicio.RegistrarAsync(Registro());
        var respuesta = await _servicio.LoginAsync(new LoginDto { Email = " ANA@correo.com ", Password = "secreta123" });
        Assert.Equal("token-1", respuesta.TokenAcceso);
    }

    [Theory]
    [InlineData("ana@correo.com", "otra-clave")]
    [InlineData("nadie@correo.com", "secreta123")]
    public async Task Login_con_datos_incorrectos_da_el_mismo_401(string email, string password)
    {
        await _servicio.RegistrarAsync(Registro());
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.LoginAsync(new LoginDto { Email = email, Password = password }));
        Assert.Equal(401, ex.Codigo);
    }

    [Fact]
    public async Task Login_rechaza_una_cuenta_desactivada()
    {
        await _servicio.RegistrarAsync(Registro());
        _repo.Datos[0].Activo = false;
        var ex = await Assert.ThrowsAsync<ReglaNegocioException>(() =>
            _servicio.LoginAsync(new LoginDto { Email = "ana@correo.com", Password = "secreta123" }));
        Assert.Equal(403, ex.Codigo);
    }
}
