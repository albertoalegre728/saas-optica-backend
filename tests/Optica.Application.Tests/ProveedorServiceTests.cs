using Optica.Application.Common.Exceptions;
using Optica.Application.Proveedores;
using Optica.Application.Proveedores.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class ProveedorServiceTests
{
    private readonly ProveedorRepositorioFake _proveedores = new();
    private readonly OrganizacionProveedorRepositorioFake _asociaciones = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly ProveedorService _servicio;

    public ProveedorServiceTests()
    {
        _servicio = new ProveedorService(_proveedores, _asociaciones, _organizaciones);
    }

    private int SembrarOrganizacion(string ruc = "20123456789")
    {
        var organizacion = Organizacion.Crear(ruc, "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);
        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private Proveedor SembrarProveedor(string ruc = "20999999999", bool activo = true)
    {
        var proveedor = Proveedor.Crear(ruc, "GRUPO OPTICO S.A.C.", null, null, null, null, null, DateTimeOffset.UtcNow);
        if (!activo)
        {
            proveedor.Desactivar();
        }

        _proveedores.Sembrar(proveedor);
        return proveedor;
    }

    private static CrearProveedorDto Solicitud(string ruc = "20999999999")
    {
        return new CrearProveedorDto(ruc, "GRUPO OPTICO S.A.C.", "OPTICA VISIÓN", "Av. Grau 123", null, null, null);
    }

    [Fact]
    public async Task CrearOAsociar_RucInexistente_CreaProveedorYAsociacion()
    {
        var organizacionId = SembrarOrganizacion();

        var dto = await _servicio.CrearOAsociarAsync(organizacionId, Solicitud());

        Assert.True(dto.Id > 0);
        Assert.True(dto.Activo);
        Assert.True(dto.AsociacionActiva);
        Assert.Single(_proveedores.Todos);
        Assert.Single(_asociaciones.Todas);
    }

    [Fact]
    public async Task CrearOAsociar_RucExistente_ReutilizaProveedorYCreaAsociacion()
    {
        var organizacionId = SembrarOrganizacion();
        var existente = SembrarProveedor("20999999999");

        var dto = await _servicio.CrearOAsociarAsync(organizacionId, Solicitud("20999999999"));

        Assert.Equal(existente.Id, dto.Id);
        Assert.Single(_proveedores.Todos);
        Assert.Single(_asociaciones.Todas);
    }

    [Fact]
    public async Task CrearOAsociar_AsociacionYaExistente_NoDuplica()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearOAsociarAsync(organizacionId, Solicitud());

        await _servicio.CrearOAsociarAsync(organizacionId, Solicitud());

        Assert.Single(_proveedores.Todos);
        Assert.Single(_asociaciones.Todas);
    }

    [Fact]
    public async Task CrearOAsociar_ConProveedorGlobalInactivo_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();
        SembrarProveedor("20999999999", activo: false);

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearOAsociarAsync(organizacionId, Solicitud("20999999999")));
    }

    [Fact]
    public async Task CrearOAsociar_ConOrganizacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearOAsociarAsync(999, Solicitud()));
    }

    [Fact]
    public async Task CrearOAsociar_ConRucInvalido_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearOAsociarAsync(organizacionId, Solicitud("123")));
    }

    [Fact]
    public async Task Listar_SoloDevuelveProveedoresAsociadosYFiltraPorEstado()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20111111111");
        var proveedorA = SembrarProveedor("20999999999");
        var proveedorB = SembrarProveedor("20888888888");
        _asociaciones.Sembrar(OrganizacionProveedor.Crear(organizacionA, proveedorA.Id, DateTimeOffset.UtcNow));
        var inactiva = OrganizacionProveedor.Crear(organizacionA, proveedorB.Id, DateTimeOffset.UtcNow);
        inactiva.Desactivar();
        _asociaciones.Sembrar(inactiva);
        var proveedorC = SembrarProveedor("20777777777");
        _asociaciones.Sembrar(OrganizacionProveedor.Crear(organizacionB, proveedorC.Id, DateTimeOffset.UtcNow));

        var activas = await _servicio.ListarAsync(organizacionA, true);
        var todas = await _servicio.ListarAsync(organizacionA, null);

        Assert.Single(activas);
        Assert.Equal(proveedorA.Id, activas[0].Id);
        Assert.Equal(2, todas.Count);
    }

    [Fact]
    public async Task Obtener_ProveedorNoAsociado_LanzaNoEncontradoException()
    {
        var organizacionId = SembrarOrganizacion();
        var proveedor = SembrarProveedor();

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(organizacionId, proveedor.Id));
    }

    [Fact]
    public async Task Obtener_ProveedorAsociado_DevuelveDto()
    {
        var organizacionId = SembrarOrganizacion();
        var proveedor = SembrarProveedor();
        _asociaciones.Sembrar(OrganizacionProveedor.Crear(organizacionId, proveedor.Id, DateTimeOffset.UtcNow));

        var dto = await _servicio.ObtenerAsync(organizacionId, proveedor.Id);

        Assert.Equal(proveedor.Id, dto.Id);
        Assert.True(dto.AsociacionActiva);
    }

    [Fact]
    public async Task DesactivarYReactivarAsociacion_CambiaSoloLaAsociacion()
    {
        var organizacionId = SembrarOrganizacion();
        var dto = await _servicio.CrearOAsociarAsync(organizacionId, Solicitud());

        await _servicio.DesactivarAsociacionAsync(organizacionId, dto.Id);
        Assert.False((await _servicio.ObtenerAsync(organizacionId, dto.Id)).AsociacionActiva);
        Assert.True(_proveedores.Todos.Single().Activo);

        await _servicio.ReactivarAsociacionAsync(organizacionId, dto.Id);
        Assert.True((await _servicio.ObtenerAsync(organizacionId, dto.Id)).AsociacionActiva);
    }

    [Fact]
    public async Task DesactivarAsociacion_NoAfectaAOtrasOrganizaciones()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20111111111");
        var proveedor = SembrarProveedor();
        _asociaciones.Sembrar(OrganizacionProveedor.Crear(organizacionA, proveedor.Id, DateTimeOffset.UtcNow));
        _asociaciones.Sembrar(OrganizacionProveedor.Crear(organizacionB, proveedor.Id, DateTimeOffset.UtcNow));

        await _servicio.DesactivarAsociacionAsync(organizacionA, proveedor.Id);

        Assert.True((await _servicio.ObtenerAsync(organizacionB, proveedor.Id)).AsociacionActiva);
    }

    [Fact]
    public async Task ReactivarAsociacion_ConProveedorGlobalInactivo_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();
        var proveedor = SembrarProveedor("20999999999", activo: false);
        var asociacion = OrganizacionProveedor.Crear(organizacionId, proveedor.Id, DateTimeOffset.UtcNow);
        asociacion.Desactivar();
        _asociaciones.Sembrar(asociacion);

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.ReactivarAsociacionAsync(organizacionId, proveedor.Id));
    }

    [Fact]
    public async Task ActualizarMaestro_ActualizaDatosYRechazaRucDuplicado()
    {
        var organizacionId = SembrarOrganizacion();
        var primero = SembrarProveedor("20999999999");
        SembrarProveedor("20888888888");

        var actualizado = await _servicio.ActualizarMaestroAsync(primero.Id,
            new ActualizarProveedorDto("20999999999", "NUEVA RAZÓN", null, null, null, null, null));
        Assert.Equal("NUEVA RAZÓN", actualizado.RazonSocial);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.ActualizarMaestroAsync(primero.Id,
            new ActualizarProveedorDto("20888888888", "RAZÓN", null, null, null, null, null)));
    }

    [Fact]
    public async Task DesactivarYReactivarGlobal_CambiaElEstadoGlobal()
    {
        var proveedor = SembrarProveedor();

        await _servicio.DesactivarGlobalAsync(proveedor.Id);
        Assert.False(_proveedores.Todos.Single().Activo);

        await _servicio.ReactivarGlobalAsync(proveedor.Id);
        Assert.True(_proveedores.Todos.Single().Activo);
    }
}
