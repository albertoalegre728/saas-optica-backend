using System.Text.Json;
using Optica.Application.Common.Exceptions;
using Optica.Application.PlatformUsers;
using Optica.Application.PlatformUsers.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class PlatformUserServiceTests
{
    private readonly PlatformUserRepositorioFake _repositorio = new();
    private readonly PlatformUserService _servicio;

    public PlatformUserServiceTests()
    {
        _servicio = new PlatformUserService(_repositorio, new PasswordHasherFake());
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActivoYNoExponePassword()
    {
        var dto = await _servicio.CrearAsync(
            new CrearPlatformUserDto("Admin", "Admin@Optica.com", "Secreta123", "Ana"));

        Assert.True(dto.Id > 0);
        Assert.Equal("Admin", dto.Username);
        Assert.Equal("admin@optica.com", dto.Email);
        Assert.Equal("Ana", dto.Nombre);
        Assert.True(dto.Activo);

        var json = JsonSerializer.Serialize(dto);
        Assert.DoesNotContain("Secreta123", json);
        Assert.DoesNotContain("hashed::", json);
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Crear_NoAlmacenaPasswordEnTextoPlano()
    {
        await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "Secreta123", "Ana"));

        var almacenado = Assert.Single(_repositorio.Todos);
        Assert.NotEqual("Secreta123", almacenado.PasswordHash);
        Assert.Equal("hashed::Secreta123", almacenado.PasswordHash);
    }

    [Fact]
    public async Task Crear_ConUsernameDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(new CrearPlatformUserDto("ADMIN", "c@d.com", "p", "Bea")));
    }

    [Fact]
    public async Task Crear_ConEmailDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(new CrearPlatformUserDto("Otro", "A@B.COM", "p", "Bea")));
    }

    [Fact]
    public async Task Crear_ConUsernameVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(new CrearPlatformUserDto("  ", "a@b.com", "p", "Ana")));
    }

    [Fact]
    public async Task Crear_ConEmailInvalido_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "invalido", "p", "Ana")));
    }

    [Fact]
    public async Task Crear_ConPasswordVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "   ", "Ana")));
    }

    [Fact]
    public async Task ObtenerPorId_Existente_DevuelveDto()
    {
        var creado = await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));

        var dto = await _servicio.ObtenerPorIdAsync(creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal("Admin", dto.Username);
    }

    [Fact]
    public async Task ObtenerPorId_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerPorIdAsync(99));
    }

    [Fact]
    public async Task Listar_SinFiltro_DevuelveTodos()
    {
        await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));
        var segundo = await _servicio.CrearAsync(new CrearPlatformUserDto("Root", "c@d.com", "p", "Bea"));
        await _servicio.DesactivarAsync(segundo.Id);

        var resultado = await _servicio.ListarAsync(null);

        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public async Task Listar_SoloActivas_ExcluyeInactivas()
    {
        await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));
        var segundo = await _servicio.CrearAsync(new CrearPlatformUserDto("Root", "c@d.com", "p", "Bea"));
        await _servicio.DesactivarAsync(segundo.Id);

        var resultado = await _servicio.ListarAsync(true);

        Assert.Single(resultado);
        Assert.Equal("Admin", resultado[0].Username);
    }

    [Fact]
    public async Task Editar_ActualizaDatos()
    {
        var creado = await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));

        var editado = await _servicio.EditarAsync(
            creado.Id, new EditarPlatformUserDto("Root", "nuevo@mail.com", "Luis"));

        Assert.Equal("Root", editado.Username);
        Assert.Equal("nuevo@mail.com", editado.Email);
        Assert.Equal("Luis", editado.Nombre);
    }

    [Fact]
    public async Task Editar_ConUsernameDeOtro_LanzaConflictoException()
    {
        await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));
        var segundo = await _servicio.CrearAsync(new CrearPlatformUserDto("Root", "c@d.com", "p", "Bea"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segundo.Id, new EditarPlatformUserDto("admin", "c@d.com", "Bea")));
    }

    [Fact]
    public async Task Editar_ConEmailDeOtro_LanzaConflictoException()
    {
        await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));
        var segundo = await _servicio.CrearAsync(new CrearPlatformUserDto("Root", "c@d.com", "p", "Bea"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segundo.Id, new EditarPlatformUserDto("Root", "A@B.COM", "Bea")));
    }

    [Fact]
    public async Task Editar_ConSusMismosDatos_NoLanzaConflicto()
    {
        var creado = await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));

        var editado = await _servicio.EditarAsync(
            creado.Id, new EditarPlatformUserDto("Admin", "a@b.com", "Ana"));

        Assert.Equal("Admin", editado.Username);
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(99, new EditarPlatformUserDto("Root", "c@d.com", "Bea")));
    }

    [Fact]
    public async Task Desactivar_MarcaInactivoYPermaneceAlmacenado()
    {
        var creado = await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));

        await _servicio.DesactivarAsync(creado.Id);

        var inactivos = await _servicio.ListarAsync(false);
        Assert.Contains(inactivos, u => u.Id == creado.Id);
        Assert.Single(_repositorio.Todos);
    }

    [Fact]
    public async Task Reactivar_MarcaActivo()
    {
        var creado = await _servicio.CrearAsync(new CrearPlatformUserDto("Admin", "a@b.com", "p", "Ana"));
        await _servicio.DesactivarAsync(creado.Id);

        await _servicio.ReactivarAsync(creado.Id);

        var activos = await _servicio.ListarAsync(true);
        Assert.Contains(activos, u => u.Id == creado.Id && u.Activo);
    }

    [Fact]
    public async Task Desactivar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.DesactivarAsync(99));
    }

    [Fact]
    public async Task Reactivar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ReactivarAsync(99));
    }
}
