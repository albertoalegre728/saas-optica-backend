using Optica.Application.Common.Exceptions;
using Optica.Application.EmpresasFiscales;
using Optica.Application.EmpresasFiscales.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class EmpresaFiscalServiceTests
{
    private readonly EmpresaFiscalRepositorioFake _empresas = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly EmpresaFiscalService _servicio;

    public EmpresaFiscalServiceTests()
    {
        _servicio = new EmpresaFiscalService(_empresas, _organizaciones);
    }

    private int SembrarOrganizacion(string ruc = "20123456789")
    {
        var organizacion = Organizacion.Crear(ruc, "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);
        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private static CrearEmpresaFiscalDto Solicitud(string ruc = "20999999999")
    {
        return new CrearEmpresaFiscalDto(
            ruc, "GRUPO OPTICO S.A.C.", "OPTICA BUENA VISION", "Av. Grau 123", "073300000");
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActiva()
    {
        var organizacionId = SembrarOrganizacion();

        var dto = await _servicio.CrearAsync(organizacionId, Solicitud());

        Assert.True(dto.Id > 0);
        Assert.Equal(organizacionId, dto.OrganizacionId);
        Assert.Equal("20999999999", dto.Ruc);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConOrganizacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(999, Solicitud()));
    }

    [Fact]
    public async Task Crear_CuandoLaOrganizacionYaTieneEmpresaFiscal_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("20999999999"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud("20888888888")));
    }

    [Fact]
    public async Task Crear_ConRucDuplicadoEnOtraOrganizacion_LanzaConflictoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20111111111");
        await _servicio.CrearAsync(organizacionA, Solicitud("20999999999"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(organizacionB, Solicitud("20999999999")));
    }

    [Fact]
    public async Task Crear_ConRucInvalido_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud("123")));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        _empresas.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(organizacionId, Solicitud()));
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud());

        var dto = await _servicio.ObtenerAsync(organizacionId);

        Assert.Equal("20999999999", dto.Ruc);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(organizacionId));
    }

    [Fact]
    public async Task Obtener_DeUnaOrganizacionSinEmpresaFiscal_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20111111111");
        await _servicio.CrearAsync(organizacionA, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(organizacionB));
    }

    [Fact]
    public async Task Editar_ActualizaDatos()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud());

        var editada = await _servicio.EditarAsync(organizacionId, new EditarEmpresaFiscalDto(
            "20777777777", "Nueva Razón", null, "Nueva Dirección", null));

        Assert.Equal("20777777777", editada.Ruc);
        Assert.Equal("Nueva Razón", editada.RazonSocial);
    }

    [Fact]
    public async Task Editar_ConRucDeOtraEmpresaFiscal_LanzaConflictoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20111111111");
        await _servicio.CrearAsync(organizacionA, Solicitud("20999999999"));
        await _servicio.CrearAsync(organizacionB, Solicitud("20888888888"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.EditarAsync(organizacionB,
            new EditarEmpresaFiscalDto("20999999999", "Razón", null, "Dirección", null)));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.EditarAsync(organizacionId,
            new EditarEmpresaFiscalDto("20999999999", "Razón", null, "Dirección", null)));
    }

    [Fact]
    public async Task Desactivar_MarcaInactiva()
    {
        var organizacionId = SembrarOrganizacion();
        var empresa = await _servicio.CrearAsync(organizacionId, Solicitud());

        await _servicio.DesactivarAsync(organizacionId);

        var dto = await _servicio.ObtenerAsync(organizacionId);
        Assert.False(dto.Activo);
        Assert.Equal(empresa.Id, dto.Id);
    }

    [Fact]
    public async Task Reactivar_MarcaActiva()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud());
        await _servicio.DesactivarAsync(organizacionId);

        await _servicio.ReactivarAsync(organizacionId);

        Assert.True((await _servicio.ObtenerAsync(organizacionId)).Activo);
    }
}
