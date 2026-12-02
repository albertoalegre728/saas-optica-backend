using System.Text.Json;
using Optica.Application.Common.Exceptions;
using Optica.Application.PlatformUsers;
using Optica.Application.Usuarios;
using Optica.Application.Usuarios.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class UsuarioServiceTests
{
    private readonly UsuarioRepositorioFake _usuarios = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly PasswordHasherFake _hasher = new();
    private readonly UsuarioService _servicio;

    public UsuarioServiceTests()
    {
        _servicio = new UsuarioService(_usuarios, _organizaciones, _hasher);
    }

    private int SembrarOrganizacion(string ruc = "20123456789")
    {
        var organizacion = Organizacion.Crear(ruc, "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);
        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private static CrearUsuarioDto Solicitud(string username = "admin", string email = "admin@optica.test")
    {
        return new CrearUsuarioDto(username, email, "Secret123", "Administrador");
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActivoYHasheaElPassword()
    {
        var organizacionId = SembrarOrganizacion();

        var dto = await _servicio.CrearAsync(organizacionId, Solicitud());

        Assert.True(dto.Id > 0);
        Assert.Equal(organizacionId, dto.OrganizacionId);
        Assert.Equal("admin", dto.Username);
        Assert.Equal("admin@optica.test", dto.Email);
        Assert.True(dto.Activo);

        var almacenado = _usuarios.Todos.Single();
        Assert.NotEqual("Secret123", almacenado.PasswordHash);
        Assert.Equal("hashed::Secret123", almacenado.PasswordHash);

        var json = JsonSerializer.Serialize(dto);
        Assert.DoesNotContain("Secret123", json);
        Assert.DoesNotContain("hashed::", json);
        Assert.DoesNotContain("password", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Crear_ConOrganizacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(999, Solicitud()));
    }

    [Fact]
    public async Task Crear_ConUsernameDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("admin", "a@optica.test"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud("ADMIN", "b@optica.test")));
    }

    [Fact]
    public async Task Crear_ConEmailDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("admin", "Admin@Optica.test"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud("otro", "ADMIN@OPTICA.TEST")));
    }

    [Fact]
    public async Task Crear_MismoUsernameEnOtraOrganizacion_LanzaConflictoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("bv-caja1", "caja1@optica.test"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(organizacionB, Solicitud("bv-caja1", "caja1b@optica.test")));
    }

    [Fact]
    public async Task Crear_MismoUsernameConMayusculasEnOtraOrganizacion_LanzaConflictoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("bv-caja1", "caja1@optica.test"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(organizacionB, Solicitud("BV-CAJA1", "caja1b@optica.test")));
    }

    [Fact]
    public async Task Crear_DistintoUsernameEnOtraOrganizacion_EsPermitido()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("bv-admin", "admin@optica.test"));

        var dto = await _servicio.CrearAsync(organizacionB, Solicitud("sol-admin", "admin@optica.test"));

        Assert.True(dto.Id > 0);
        Assert.Equal(organizacionB, dto.OrganizacionId);
    }

    [Fact]
    public async Task Crear_MismoEmailEnOtraOrganizacion_EsPermitido()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("bv-admin", "admin@optica.test"));

        var dto = await _servicio.CrearAsync(organizacionB, Solicitud("sol-admin", "admin@optica.test"));

        Assert.Equal("admin@optica.test", dto.Email);
    }

    [Fact]
    public async Task Crear_ConPasswordVacio_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud() with { Password = "   " }));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        _usuarios.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(organizacionId, Solicitud()));
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        var dto = await _servicio.ObtenerAsync(organizacionId, creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal("admin", dto.Username);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(organizacionId, 99));
    }

    [Fact]
    public async Task Obtener_DeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var creado = await _servicio.CrearAsync(organizacionA, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(organizacionB, creado.Id));
    }

    [Fact]
    public async Task Listar_DevuelveSoloLosUsuariosDeLaOrganizacionYFiltraPorEstado()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("admin", "admin@optica.test"));
        var segundo = await _servicio.CrearAsync(organizacionA, Solicitud("vendedor", "vendedor@optica.test"));
        await _servicio.CrearAsync(organizacionB, Solicitud("admin-b", "admin-b@optica.test"));
        await _servicio.DesactivarAsync(organizacionA, segundo.Id);

        Assert.Equal(2, (await _servicio.ListarAsync(organizacionA, null)).Count);
        Assert.Single(await _servicio.ListarAsync(organizacionA, true));
        Assert.Single(await _servicio.ListarAsync(organizacionA, false));
    }

    [Fact]
    public async Task Editar_ActualizaDatos()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        var editado = await _servicio.EditarAsync(
            organizacionId, creado.Id, new EditarUsuarioDto("root", "root@optica.test", "Root"));

        Assert.Equal("root", editado.Username);
        Assert.Equal("root@optica.test", editado.Email);
        Assert.Equal("Root", editado.Nombre);
    }

    [Fact]
    public async Task Editar_ConservandoSuPropioUsername_EsPermitido()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud("admin", "admin@optica.test"));

        var editado = await _servicio.EditarAsync(
            organizacionId, creado.Id, new EditarUsuarioDto("admin", "nuevo@optica.test", "Nuevo"));

        Assert.Equal("admin", editado.Username);
        Assert.Equal("nuevo@optica.test", editado.Email);
    }

    [Fact]
    public async Task Editar_AUsernameDeOtroUsuarioDeOtraOrganizacion_LanzaConflictoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("bv-caja1", "caja1@optica.test"));
        var deOtraOrganizacion =
            await _servicio.CrearAsync(organizacionB, Solicitud("sol-admin", "sol@optica.test"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.EditarAsync(
            organizacionB,
            deOtraOrganizacion.Id,
            new EditarUsuarioDto("BV-CAJA1", "sol@optica.test", "Sol")));
    }

    [Fact]
    public async Task Editar_AUnUsernameDeOtroUsuario_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("admin", "admin@optica.test"));
        var segundo = await _servicio.CrearAsync(organizacionId, Solicitud("vendedor", "vendedor@optica.test"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.EditarAsync(
            organizacionId, segundo.Id, new EditarUsuarioDto("admin", "vendedor@optica.test", "Vendedor")));
    }

    [Fact]
    public async Task Desactivar_MarcaInactivo()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        await _servicio.DesactivarAsync(organizacionId, creado.Id);

        Assert.False((await _servicio.ObtenerAsync(organizacionId, creado.Id)).Activo);
    }

    [Fact]
    public async Task Reactivar_MarcaActivo()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());
        await _servicio.DesactivarAsync(organizacionId, creado.Id);

        await _servicio.ReactivarAsync(organizacionId, creado.Id);

        Assert.True((await _servicio.ObtenerAsync(organizacionId, creado.Id)).Activo);
    }

    [Fact]
    public async Task CambiarPassword_ActualizaElHash()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        await _servicio.CambiarPasswordAsync(organizacionId, creado.Id, new CambiarPasswordDto("NuevaClave456"));

        Assert.Equal("hashed::NuevaClave456", _usuarios.Todos.Single().PasswordHash);
    }

    [Fact]
    public async Task CambiarPassword_ConPasswordVacio_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CambiarPasswordAsync(organizacionId, creado.Id, new CambiarPasswordDto("  ")));
    }

    [Fact]
    public async Task CambiarPassword_UsuarioDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var creado = await _servicio.CrearAsync(organizacionA, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CambiarPasswordAsync(
            organizacionB, creado.Id, new CambiarPasswordDto("Otra123")));
    }
}
