using Optica.Application.Common.Exceptions;
using Optica.Application.Roles;
using Optica.Application.Roles.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class RolServiceTests
{
    private readonly RolRepositorioFake _roles = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly RolService _servicio;

    public RolServiceTests()
    {
        _servicio = new RolService(_roles, _organizaciones);
    }

    private int SembrarOrganizacion(string ruc = "20123456789")
    {
        var organizacion = Organizacion.Crear(ruc, "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);
        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private static CrearRolDto Solicitud(string nombre = "Administrador")
    {
        return new CrearRolDto(nombre, "Acceso total");
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActivo()
    {
        var organizacionId = SembrarOrganizacion();

        var dto = await _servicio.CrearAsync(organizacionId, Solicitud("  Administrador  "));

        Assert.True(dto.Id > 0);
        Assert.Equal(organizacionId, dto.OrganizacionId);
        Assert.Equal("Administrador", dto.Nombre);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConOrganizacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(999, Solicitud()));
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud("   ")));
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("Administrador"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud("  ADMINISTRADOR  ")));
    }

    [Fact]
    public async Task Crear_MismoNombreEnOtraOrganizacion_EsPermitido()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("Administrador"));

        var dto = await _servicio.CrearAsync(organizacionB, Solicitud("Administrador"));

        Assert.True(dto.Id > 0);
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        _roles.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(organizacionId, Solicitud()));
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        var dto = await _servicio.ObtenerAsync(organizacionId, creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal("Administrador", dto.Nombre);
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
    public async Task Listar_DevuelveSoloLosRolesDeLaOrganizacion()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("Administrador"));
        await _servicio.CrearAsync(organizacionB, Solicitud("Administrador"));

        var resultado = await _servicio.ListarAsync(organizacionA);

        Assert.Single(resultado);
        Assert.Equal(organizacionA, resultado[0].OrganizacionId);
    }

    [Fact]
    public async Task Editar_ActualizaNombreYDescripcion()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        var editado = await _servicio.EditarAsync(
            organizacionId, creado.Id, new EditarRolDto("Supervisor", null));

        Assert.Equal("Supervisor", editado.Nombre);
        Assert.Null(editado.Descripcion);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtroRol_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("Administrador"));
        var segundo = await _servicio.CrearAsync(organizacionId, Solicitud("Supervisor"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(organizacionId, segundo.Id, new EditarRolDto("administrador", null)));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud("Administrador"));

        var editado = await _servicio.EditarAsync(
            organizacionId, creado.Id, new EditarRolDto("Administrador", "Otra"));

        Assert.Equal("Administrador", editado.Nombre);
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
    public async Task Editar_RolDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var creado = await _servicio.CrearAsync(organizacionA, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(organizacionB, creado.Id, new EditarRolDto("Otro", null)));
    }

    [Fact]
    public async Task Desactivar_RolDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var creado = await _servicio.CrearAsync(organizacionA, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.DesactivarAsync(organizacionB, creado.Id));
    }

    [Fact]
    public async Task Reactivar_RolDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var creado = await _servicio.CrearAsync(organizacionA, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ReactivarAsync(organizacionB, creado.Id));
    }
}
