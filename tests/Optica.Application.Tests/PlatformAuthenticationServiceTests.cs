using Optica.Application.PlatformAuthentication;
using Optica.Application.PlatformAuthentication.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

public class PlatformAuthenticationServiceTests
{
    private readonly PlatformUserRepositorioFake _repositorio = new();
    private readonly PasswordHasherFake _hasher = new();
    private readonly FakeTokenGenerator _tokenGenerator = new();
    private readonly PlatformAuthenticationService _servicio;

    public PlatformAuthenticationServiceTests()
    {
        _servicio = new PlatformAuthenticationService(_repositorio, _hasher, _tokenGenerator);
    }

    private PlatformUser SembrarUsuario(string password, bool activo = true)
    {
        var usuario = PlatformUser.Crear(
            "admin", "admin@optica.com", _hasher.Hashear(password), "Administrador", DateTimeOffset.UtcNow);

        if (!activo)
        {
            usuario.Desactivar();
        }

        _repositorio.Sembrar(usuario);
        return usuario;
    }

    [Fact]
    public async Task Autenticar_ConCredencialesValidas_DevuelveTokenParaElUsuario()
    {
        var usuario = SembrarUsuario("Secret123!");

        var token = await _servicio.AutenticarAsync(new LoginPlatformUserDto("admin", "Secret123!"));

        Assert.NotNull(token);
        Assert.Equal($"token-{usuario.Id}", token!.AccessToken);
        Assert.Equal(3600, token.ExpiraEnSegundos);
        Assert.NotNull(_tokenGenerator.UltimoUsuario);
        Assert.Equal(usuario.Id, _tokenGenerator.UltimoUsuario!.Id);
    }

    [Fact]
    public async Task Autenticar_ConUsernameInexistente_DevuelveNull()
    {
        SembrarUsuario("Secret123!");

        var token = await _servicio.AutenticarAsync(new LoginPlatformUserDto("nadie", "Secret123!"));

        Assert.Null(token);
    }

    [Fact]
    public async Task Autenticar_ConPasswordIncorrecta_DevuelveNull()
    {
        SembrarUsuario("Secret123!");

        var token = await _servicio.AutenticarAsync(new LoginPlatformUserDto("admin", "incorrecta"));

        Assert.Null(token);
    }

    [Fact]
    public async Task Autenticar_ConUsuarioInactivo_DevuelveNull()
    {
        SembrarUsuario("Secret123!", activo: false);

        var token = await _servicio.AutenticarAsync(new LoginPlatformUserDto("admin", "Secret123!"));

        Assert.Null(token);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public async Task Autenticar_ConPasswordVacio_DevuelveNull(string? password)
    {
        SembrarUsuario("Secret123!");

        var token = await _servicio.AutenticarAsync(new LoginPlatformUserDto("admin", password!));

        Assert.Null(token);
    }

    [Fact]
    public async Task Autenticar_ConUsernameCaseInsensitive_DevuelveToken()
    {
        SembrarUsuario("Secret123!");

        var token = await _servicio.AutenticarAsync(new LoginPlatformUserDto("ADMIN", "Secret123!"));

        Assert.NotNull(token);
    }
}
