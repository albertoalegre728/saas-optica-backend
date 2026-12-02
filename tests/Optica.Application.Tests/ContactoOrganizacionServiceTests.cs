using Optica.Application.Common.Exceptions;
using Optica.Application.ContactosOrganizacion;
using Optica.Application.ContactosOrganizacion.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class ContactoOrganizacionServiceTests
{
    private readonly ContactoOrganizacionRepositorioFake _contactos = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly ContactoOrganizacionService _servicio;

    public ContactoOrganizacionServiceTests()
    {
        _servicio = new ContactoOrganizacionService(_contactos, _organizaciones);
    }

    private int SembrarOrganizacion(string ruc = "20123456789")
    {
        var organizacion = Organizacion.Crear(ruc, "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);
        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private static CrearContactoOrganizacionDto SolicitudCrear(string dni = "12345678", bool esPrincipal = false)
    {
        return new CrearContactoOrganizacionDto(
            "Juan", "Pérez", "Gómez", dni, "juan@optica.test", "014567890", "987654321", "Gerente", esPrincipal);
    }

    [Fact]
    public async Task Crear_ConDatosValidos_CreaActivo()
    {
        var organizacionId = SembrarOrganizacion();

        var dto = await _servicio.CrearAsync(organizacionId, SolicitudCrear());

        Assert.True(dto.Id > 0);
        Assert.Equal(organizacionId, dto.OrganizacionId);
        Assert.Equal("Juan", dto.Nombres);
        Assert.Equal("Pérez", dto.ApellidoPaterno);
        Assert.True(dto.Activo);
        Assert.False(dto.EsPrincipal);
    }

    [Fact]
    public async Task Crear_ConOrganizacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.CrearAsync(999, SolicitudCrear()));
    }

    [Fact]
    public async Task Crear_ConDniInvalido_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(organizacionId, SolicitudCrear("123")));
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudCrear());

        var dto = await _servicio.ObtenerAsync(organizacionId, creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal("12345678", dto.Dni);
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
        var creado = await _servicio.CrearAsync(organizacionA, SolicitudCrear());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(organizacionB, creado.Id));
    }

    [Fact]
    public async Task Listar_DevuelveSoloLosContactosDeLaOrganizacion()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, SolicitudCrear("11111111"));
        await _servicio.CrearAsync(organizacionB, SolicitudCrear("22222222"));

        var resultado = await _servicio.ListarAsync(organizacionA, null);

        Assert.Single(resultado);
        Assert.Equal(organizacionA, resultado[0].OrganizacionId);
    }

    [Fact]
    public async Task Listar_FiltraPorActivo()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, SolicitudCrear("11111111"));
        var segundo = await _servicio.CrearAsync(organizacionId, SolicitudCrear("22222222"));
        await _servicio.DesactivarAsync(organizacionId, segundo.Id);

        var activos = await _servicio.ListarAsync(organizacionId, true);
        var inactivos = await _servicio.ListarAsync(organizacionId, false);

        Assert.Single(activos);
        Assert.Single(inactivos);
        Assert.Equal(segundo.Id, inactivos[0].Id);
    }

    [Fact]
    public async Task Editar_ActualizaDatos()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudCrear());

        var editado = await _servicio.EditarAsync(organizacionId, creado.Id, new EditarContactoOrganizacionDto(
            "María", "López", "Díaz", "87654321", "maria@optica.test", null, null, "Jefa", false));

        Assert.Equal("María", editado.Nombres);
        Assert.Equal("López", editado.ApellidoPaterno);
        Assert.Equal("87654321", editado.Dni);
        Assert.Equal("Jefa", editado.Cargo);
    }

    [Fact]
    public async Task Desactivar_MarcaInactivo()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudCrear());

        await _servicio.DesactivarAsync(organizacionId, creado.Id);

        var inactivos = await _servicio.ListarAsync(organizacionId, false);
        Assert.Contains(inactivos, c => c.Id == creado.Id);
    }

    [Fact]
    public async Task Reactivar_MarcaActivo()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudCrear());
        await _servicio.DesactivarAsync(organizacionId, creado.Id);

        await _servicio.ReactivarAsync(organizacionId, creado.Id);

        var activos = await _servicio.ListarAsync(organizacionId, true);
        Assert.Contains(activos, c => c.Id == creado.Id && c.Activo);
    }

    [Fact]
    public async Task Crear_SegundoPrincipal_DejaDeSerPrincipalElAnterior()
    {
        var organizacionId = SembrarOrganizacion();
        var primero = await _servicio.CrearAsync(organizacionId, SolicitudCrear("11111111", esPrincipal: true));

        var segundo = await _servicio.CrearAsync(organizacionId, SolicitudCrear("22222222", esPrincipal: true));

        var almacenados = _contactos.Todos.Where(c => c.OrganizacionId == organizacionId).ToList();
        Assert.True(almacenados.Single(c => c.Id == segundo.Id).EsPrincipal);
        Assert.False(almacenados.Single(c => c.Id == primero.Id).EsPrincipal);
    }

    [Fact]
    public async Task Editar_APrincipal_DejaDeSerPrincipalElAnterior()
    {
        var organizacionId = SembrarOrganizacion();
        var primero = await _servicio.CrearAsync(organizacionId, SolicitudCrear("11111111", esPrincipal: true));
        var segundo = await _servicio.CrearAsync(organizacionId, SolicitudCrear("22222222"));

        await _servicio.EditarAsync(organizacionId, segundo.Id, new EditarContactoOrganizacionDto(
            "Juan", "Pérez", "Gómez", "22222222", null, null, null, null, true));

        var almacenados = _contactos.Todos.Where(c => c.OrganizacionId == organizacionId).ToList();
        Assert.True(almacenados.Single(c => c.Id == segundo.Id).EsPrincipal);
        Assert.False(almacenados.Single(c => c.Id == primero.Id).EsPrincipal);
    }

    [Fact]
    public async Task Desactivar_Principal_DejaDeSerPrincipal()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudCrear(esPrincipal: true));

        await _servicio.DesactivarAsync(organizacionId, creado.Id);

        var almacenado = _contactos.Todos.Single(c => c.Id == creado.Id);
        Assert.False(almacenado.Activo);
        Assert.False(almacenado.EsPrincipal);
    }

    [Fact]
    public async Task Editar_ContactoDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var creado = await _servicio.CrearAsync(organizacionA, SolicitudCrear());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.EditarAsync(
            organizacionB, creado.Id, new EditarContactoOrganizacionDto(
                "Juan", "Pérez", "Gómez", "12345678", null, null, null, null, false)));
    }
}
