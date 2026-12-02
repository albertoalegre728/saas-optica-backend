using Optica.Application.Authentication;
using Optica.Application.Authentication.DTOs;
using Optica.Application.Common.Exceptions;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

public class OrganizacionAuthenticationServiceTests
{
    private readonly UsuarioRepositorioFake _usuarios = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly UsuarioTiendaRepositorioFake _asignaciones = new();
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly PasswordHasherFake _hasher = new();
    private readonly FakeTokenGenerator _tokenGenerator = new();
    private readonly OrganizacionAuthenticationService _servicio;

    private long _siguienteRuc = 20100000000;
    private int _siguienteTienda;

    public OrganizacionAuthenticationServiceTests()
    {
        _servicio = new OrganizacionAuthenticationService(
            _usuarios,
            _organizaciones,
            _hasher,
            _tokenGenerator,
            new TiendaSeleccionService(_asignaciones, _tiendas));
    }

    private int SembrarOrganizacion(bool activo = true)
    {
        var organizacion = Organizacion.Crear(
            (_siguienteRuc++).ToString(), "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);

        if (!activo)
        {
            organizacion.Desactivar();
        }

        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private Usuario SembrarUsuario(
        int organizacionId, string username, string password, bool activo = true)
    {
        var usuario = Usuario.Crear(
            organizacionId,
            username,
            $"{username}@optica.test",
            _hasher.Hashear(password),
            "Nombre",
            DateTimeOffset.UtcNow);

        if (!activo)
        {
            usuario.Desactivar();
        }

        _usuarios.Sembrar(usuario);
        return usuario;
    }

    private Tienda SembrarTienda(int organizacionId, bool activo = true)
    {
        _siguienteTienda++;
        var tienda = Tienda.Crear(
            organizacionId,
            $"Tienda {_siguienteTienda}",
            "Dirección",
            null,
            null,
            DateTimeOffset.UtcNow);

        if (!activo)
        {
            tienda.Desactivar();
        }

        _tiendas.Sembrar(tienda);
        return tienda;
    }

    private void SembrarAsignacion(int organizacionId, int usuarioId, int tiendaId)
    {
        _asignaciones.Sembrar(UsuarioTienda.Crear(
            organizacionId, usuarioId, tiendaId, DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task Autenticar_ConCredencialesValidas_DevuelveTokenConOrganizacionYTienda()
    {
        var organizacionId = SembrarOrganizacion();
        var usuario = SembrarUsuario(organizacionId, "bv-admin", "Secret123!");
        var tienda = SembrarTienda(organizacionId);
        SembrarAsignacion(organizacionId, usuario.Id, tienda.Id);

        var token = await _servicio.AutenticarAsync(new LoginUsuarioDto("bv-admin", "Secret123!"));

        Assert.NotNull(token);
        Assert.Equal($"token-org-{usuario.Id}", token!.AccessToken);
        Assert.Equal(3600, token.ExpiraEnSegundos);
        Assert.NotNull(_tokenGenerator.UltimoUsuarioOrganizacion);
        Assert.Equal(usuario.Id, _tokenGenerator.UltimoUsuarioOrganizacion!.Id);
        Assert.Equal(organizacionId, _tokenGenerator.UltimoUsuarioOrganizacion.OrganizacionId);
        Assert.Equal(tienda.Id, _tokenGenerator.UltimaTiendaId);
    }

    [Fact]
    public async Task Autenticar_ConUsernameCaseInsensitive_DevuelveToken()
    {
        var organizacionId = SembrarOrganizacion();
        var usuario = SembrarUsuario(organizacionId, "bv-admin", "Secret123!");
        var tienda = SembrarTienda(organizacionId);
        SembrarAsignacion(organizacionId, usuario.Id, tienda.Id);

        var token = await _servicio.AutenticarAsync(new LoginUsuarioDto("BV-ADMIN", "Secret123!"));

        Assert.NotNull(token);
    }

    [Fact]
    public async Task Autenticar_BuscaElUsernameGlobalmenteSinOrganizacion()
    {
        var organizacionA = SembrarOrganizacion();
        var organizacionB = SembrarOrganizacion();
        SembrarUsuario(organizacionA, "bv-admin", "Secret123!");
        var usuarioB = SembrarUsuario(organizacionB, "sol-admin", "Secret123!");
        var tiendaB = SembrarTienda(organizacionB);
        SembrarAsignacion(organizacionB, usuarioB.Id, tiendaB.Id);

        var token = await _servicio.AutenticarAsync(new LoginUsuarioDto("sol-admin", "Secret123!"));

        Assert.NotNull(token);
        Assert.Equal(usuarioB.Id, _tokenGenerator.UltimoUsuarioOrganizacion!.Id);
        Assert.Equal(organizacionB, _tokenGenerator.UltimoUsuarioOrganizacion.OrganizacionId);
        Assert.Equal(tiendaB.Id, _tokenGenerator.UltimaTiendaId);
    }

    [Fact]
    public async Task Autenticar_ConVariasTiendas_SeleccionaLaDeMenorId()
    {
        var organizacionId = SembrarOrganizacion();
        var usuario = SembrarUsuario(organizacionId, "bv-admin", "Secret123!");
        var primera = SembrarTienda(organizacionId);
        var segunda = SembrarTienda(organizacionId);
        SembrarAsignacion(organizacionId, usuario.Id, segunda.Id);
        SembrarAsignacion(organizacionId, usuario.Id, primera.Id);

        await _servicio.AutenticarAsync(new LoginUsuarioDto("bv-admin", "Secret123!"));

        Assert.Equal(primera.Id, _tokenGenerator.UltimaTiendaId);
    }

    [Fact]
    public async Task Autenticar_IgnoraTiendasInactivas()
    {
        var organizacionId = SembrarOrganizacion();
        var usuario = SembrarUsuario(organizacionId, "bv-admin", "Secret123!");
        var inactiva = SembrarTienda(organizacionId, activo: false);
        var activa = SembrarTienda(organizacionId);
        SembrarAsignacion(organizacionId, usuario.Id, inactiva.Id);
        SembrarAsignacion(organizacionId, usuario.Id, activa.Id);

        await _servicio.AutenticarAsync(new LoginUsuarioDto("bv-admin", "Secret123!"));

        Assert.Equal(activa.Id, _tokenGenerator.UltimaTiendaId);
    }

    [Fact]
    public async Task Autenticar_SinTiendasActivas_LanzaSinTiendaAsignadaException()
    {
        var organizacionId = SembrarOrganizacion();
        SembrarUsuario(organizacionId, "bv-admin", "Secret123!");
        var inactiva = SembrarTienda(organizacionId, activo: false);
        SembrarAsignacion(organizacionId, _usuarios.Todos.Single().Id, inactiva.Id);

        await Assert.ThrowsAsync<SinTiendaAsignadaException>(
            () => _servicio.AutenticarAsync(new LoginUsuarioDto("bv-admin", "Secret123!")));
    }

    [Fact]
    public async Task Autenticar_SinAsignaciones_LanzaSinTiendaAsignadaException()
    {
        var organizacionId = SembrarOrganizacion();
        SembrarUsuario(organizacionId, "bv-admin", "Secret123!");
        SembrarTienda(organizacionId);

        await Assert.ThrowsAsync<SinTiendaAsignadaException>(
            () => _servicio.AutenticarAsync(new LoginUsuarioDto("bv-admin", "Secret123!")));
    }

    [Fact]
    public async Task Autenticar_ConPasswordIncorrecta_DevuelveNull()
    {
        var organizacionId = SembrarOrganizacion();
        SembrarUsuario(organizacionId, "bv-admin", "Secret123!");

        Assert.Null(await _servicio.AutenticarAsync(new LoginUsuarioDto("bv-admin", "incorrecta")));
    }

    [Fact]
    public async Task Autenticar_ConUsernameInexistente_DevuelveNull()
    {
        SembrarOrganizacion();

        Assert.Null(await _servicio.AutenticarAsync(new LoginUsuarioDto("no-existe", "Secret123!")));
    }

    [Fact]
    public async Task Autenticar_ConUsuarioInactivo_DevuelveNull()
    {
        var organizacionId = SembrarOrganizacion();
        SembrarUsuario(organizacionId, "bv-admin", "Secret123!", activo: false);

        Assert.Null(await _servicio.AutenticarAsync(new LoginUsuarioDto("bv-admin", "Secret123!")));
    }

    [Fact]
    public async Task Autenticar_ConOrganizacionInactiva_DevuelveNull()
    {
        var organizacionId = SembrarOrganizacion(activo: false);
        SembrarUsuario(organizacionId, "bv-admin", "Secret123!");

        Assert.Null(await _servicio.AutenticarAsync(new LoginUsuarioDto("bv-admin", "Secret123!")));
    }

    [Theory]
    [InlineData("", "Secret123!")]
    [InlineData("   ", "Secret123!")]
    [InlineData("bv-admin", "")]
    [InlineData("bv-admin", "   ")]
    public async Task Autenticar_ConCamposVacios_DevuelveNull(string username, string password)
    {
        var organizacionId = SembrarOrganizacion();
        SembrarUsuario(organizacionId, "bv-admin", "Secret123!");

        Assert.Null(await _servicio.AutenticarAsync(new LoginUsuarioDto(username, password)));
    }
}
