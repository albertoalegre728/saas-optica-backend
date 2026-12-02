using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones;
using Optica.Application.Organizaciones.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class OrganizacionServiceTests
{
    private readonly OrganizacionRepositorioFake _repositorio = new();
    private readonly OrganizacionService _servicio;

    public OrganizacionServiceTests()
    {
        _servicio = new OrganizacionService(_repositorio);
    }

    private static CrearOrganizacionDto SolicitudCrear(string ruc = "20123456789")
    {
        return new CrearOrganizacionDto(ruc, "Óptica Central S.A.C.", "Av. Siempre Viva 123", "999888777", null);
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActiva()
    {
        var dto = await _servicio.CrearAsync(SolicitudCrear("  20123456789  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("20123456789", dto.Ruc);
        Assert.Equal("Óptica Central S.A.C.", dto.RazonSocial);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConRucDuplicado_LanzaConflictoException()
    {
        await _servicio.CrearAsync(SolicitudCrear("20123456789"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(SolicitudCrear("  20123456789  ")));
    }

    [Fact]
    public async Task Crear_ConRucInvalido_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(SolicitudCrear("123")));
    }

    [Fact]
    public async Task Crear_ConRazonSocialVacia_LanzaReglaDeDominioException()
    {
        var solicitud = new CrearOrganizacionDto("20123456789", "   ", "Av. Siempre Viva 123", null, null);

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(solicitud));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflictoDeUnicidad_LanzaConflictoException()
    {
        _repositorio.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(SolicitudCrear()));
    }

    [Fact]
    public async Task ObtenerPorId_Existente_DevuelveDto()
    {
        var creada = await _servicio.CrearAsync(SolicitudCrear());

        var dto = await _servicio.ObtenerPorIdAsync(creada.Id);

        Assert.Equal(creada.Id, dto.Id);
        Assert.Equal("20123456789", dto.Ruc);
    }

    [Fact]
    public async Task ObtenerPorId_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerPorIdAsync(99));
    }

    [Fact]
    public async Task Listar_SinFiltro_DevuelveTodas()
    {
        await _servicio.CrearAsync(SolicitudCrear("20123456789"));
        var segunda = await _servicio.CrearAsync(SolicitudCrear("20999999999"));
        await _servicio.DesactivarAsync(segunda.Id);

        var resultado = await _servicio.ListarAsync(null);

        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public async Task Listar_SoloActivas_ExcluyeInactivas()
    {
        await _servicio.CrearAsync(SolicitudCrear("20123456789"));
        var segunda = await _servicio.CrearAsync(SolicitudCrear("20999999999"));
        await _servicio.DesactivarAsync(segunda.Id);

        var resultado = await _servicio.ListarAsync(true);

        Assert.Single(resultado);
        Assert.Equal("20123456789", resultado[0].Ruc);
    }

    [Fact]
    public async Task Listar_SoloInactivas_DevuelveInactivas()
    {
        var primera = await _servicio.CrearAsync(SolicitudCrear("20123456789"));
        await _servicio.CrearAsync(SolicitudCrear("20999999999"));
        await _servicio.DesactivarAsync(primera.Id);

        var resultado = await _servicio.ListarAsync(false);

        Assert.Single(resultado);
        Assert.Equal(primera.Id, resultado[0].Id);
    }

    [Fact]
    public async Task Editar_ActualizaDatos()
    {
        var creada = await _servicio.CrearAsync(SolicitudCrear());

        var editada = await _servicio.EditarAsync(
            creada.Id, new EditarOrganizacionDto("20999999999", "Nueva Razón", "Nueva Dirección", null, "988777666"));

        Assert.Equal("20999999999", editada.Ruc);
        Assert.Equal("Nueva Razón", editada.RazonSocial);
        Assert.Equal("Nueva Dirección", editada.Direccion);
        Assert.Equal("988777666", editada.Celular);
    }

    [Fact]
    public async Task Editar_AUnRucDeOtraOrganizacion_LanzaConflictoException()
    {
        await _servicio.CrearAsync(SolicitudCrear("20123456789"));
        var segunda = await _servicio.CrearAsync(SolicitudCrear("20999999999"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segunda.Id, new EditarOrganizacionDto("20123456789", "Razón", "Dirección", null, null)));
    }

    [Fact]
    public async Task Editar_ConElMismoRuc_NoGeneraConflicto()
    {
        var creada = await _servicio.CrearAsync(SolicitudCrear("20123456789"));

        var editada = await _servicio.EditarAsync(
            creada.Id, new EditarOrganizacionDto("20123456789", "Otra Razón", "Otra Dirección", null, null));

        Assert.Equal("20123456789", editada.Ruc);
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(99, new EditarOrganizacionDto("20123456789", "Razón", "Dirección", null, null)));
    }

    [Fact]
    public async Task Desactivar_MarcaInactiva()
    {
        var creada = await _servicio.CrearAsync(SolicitudCrear());

        await _servicio.DesactivarAsync(creada.Id);

        var inactivas = await _servicio.ListarAsync(false);
        Assert.Contains(inactivas, o => o.Id == creada.Id);
    }

    [Fact]
    public async Task Desactivar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.DesactivarAsync(99));
    }

    [Fact]
    public async Task Reactivar_MarcaActiva()
    {
        var creada = await _servicio.CrearAsync(SolicitudCrear());
        await _servicio.DesactivarAsync(creada.Id);

        await _servicio.ReactivarAsync(creada.Id);

        var activas = await _servicio.ListarAsync(true);
        Assert.Contains(activas, o => o.Id == creada.Id && o.Activo);
    }

    [Fact]
    public async Task Reactivar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ReactivarAsync(99));
    }
}
