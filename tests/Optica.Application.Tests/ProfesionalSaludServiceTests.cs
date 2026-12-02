using Optica.Application.Common.Exceptions;
using Optica.Application.ProfesionalesSalud;
using Optica.Domain.Entities;
using Optica.Domain.Enums;

namespace Optica.Application.Tests;

public class ProfesionalSaludServiceTests
{
    private readonly ProfesionalSaludRepositorioFake _profesionales = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly TrabajadorRepositorioFake _trabajadores = new();
    private readonly ProfesionalSaludService _servicio;

    private int _contador;

    public ProfesionalSaludServiceTests()
    {
        _servicio = new ProfesionalSaludService(_profesionales, _organizaciones, _trabajadores);
    }

    private int SembrarOrganizacion(string ruc = "20123456789")
    {
        var organizacion = Organizacion.Crear(ruc, "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);
        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private Trabajador SembrarTrabajador(int organizacionId)
    {
        _contador++;
        var trabajador = Trabajador.Crear(
            organizacionId, TipoDocumentoTrabajador.DNI, _contador.ToString("D8"), "Juan", "Pérez", "Gómez",
            null, null, null, null, null, "Optómetra", null, new DateOnly(2024, 1, 15), DateTimeOffset.UtcNow);
        _trabajadores.Sembrar(trabajador);
        return trabajador;
    }

    [Fact]
    public async Task Crear_ConTrabajadorDeLaMismaOrganizacion_RegistraActivo()
    {
        var organizacionId = SembrarOrganizacion();
        var trabajador = SembrarTrabajador(organizacionId);

        var dto = await _servicio.CrearAsync(organizacionId, trabajador.Id);

        Assert.True(dto.Id > 0);
        Assert.Equal(organizacionId, dto.OrganizacionId);
        Assert.Equal(trabajador.Id, dto.TrabajadorId);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConOrganizacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(999, 1));
    }

    [Fact]
    public async Task Crear_ConTrabajadorInexistente_LanzaNoEncontradoException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(organizacionId, 999));
    }

    [Fact]
    public async Task Crear_ConTrabajadorDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var trabajadorB = SembrarTrabajador(organizacionB);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(organizacionA, trabajadorB.Id));
    }

    [Fact]
    public async Task Crear_TrabajadorYaRegistrado_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        var trabajador = SembrarTrabajador(organizacionId);
        await _servicio.CrearAsync(organizacionId, trabajador.Id);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(organizacionId, trabajador.Id));
    }

    [Fact]
    public async Task Crear_ConMismoTrabajadorEnOtraOrganizacion_NoAplica()
    {
        var organizacionId = SembrarOrganizacion();
        var trabajador = SembrarTrabajador(organizacionId);
        await _servicio.CrearAsync(organizacionId, trabajador.Id);

        Assert.Single(_profesionales.Todos);
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        var trabajador = SembrarTrabajador(organizacionId);
        _profesionales.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(organizacionId, trabajador.Id));
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var organizacionId = SembrarOrganizacion();
        var trabajador = SembrarTrabajador(organizacionId);
        var creado = await _servicio.CrearAsync(organizacionId, trabajador.Id);

        var dto = await _servicio.ObtenerAsync(organizacionId, creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal(trabajador.Id, dto.TrabajadorId);
    }

    [Fact]
    public async Task Obtener_DeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var trabajador = SembrarTrabajador(organizacionA);
        var creado = await _servicio.CrearAsync(organizacionA, trabajador.Id);

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(organizacionB, creado.Id));
    }

    [Fact]
    public async Task Listar_PorDefectoDevuelveActivosYConOpcionIncluyeInactivos()
    {
        var organizacionId = SembrarOrganizacion();
        var trabajadorA = SembrarTrabajador(organizacionId);
        var trabajadorB = SembrarTrabajador(organizacionId);
        await _servicio.CrearAsync(organizacionId, trabajadorA.Id);
        var segundo = await _servicio.CrearAsync(organizacionId, trabajadorB.Id);
        await _servicio.DesactivarAsync(organizacionId, segundo.Id);

        var activos = await _servicio.ListarAsync(organizacionId, incluirInactivos: false);
        var todos = await _servicio.ListarAsync(organizacionId, incluirInactivos: true);

        Assert.Single(activos);
        Assert.Equal(2, todos.Count);
    }

    [Fact]
    public async Task Desactivar_MarcaInactivoYPermaneceAlmacenado()
    {
        var organizacionId = SembrarOrganizacion();
        var trabajador = SembrarTrabajador(organizacionId);
        var creado = await _servicio.CrearAsync(organizacionId, trabajador.Id);

        await _servicio.DesactivarAsync(organizacionId, creado.Id);

        Assert.False((await _servicio.ObtenerAsync(organizacionId, creado.Id)).Activo);
        Assert.Single(_profesionales.Todos);
    }

    [Fact]
    public async Task Reactivar_MarcaActivo()
    {
        var organizacionId = SembrarOrganizacion();
        var trabajador = SembrarTrabajador(organizacionId);
        var creado = await _servicio.CrearAsync(organizacionId, trabajador.Id);
        await _servicio.DesactivarAsync(organizacionId, creado.Id);

        await _servicio.ReactivarAsync(organizacionId, creado.Id);

        Assert.True((await _servicio.ObtenerAsync(organizacionId, creado.Id)).Activo);
    }

    [Fact]
    public async Task Desactivar_Inexistente_LanzaNoEncontradoException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.DesactivarAsync(organizacionId, 999));
    }
}
