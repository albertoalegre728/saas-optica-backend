using Optica.Application.Common.Exceptions;
using Optica.Application.Tiendas;
using Optica.Application.Tiendas.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class TiendaServiceTests
{
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly TiendaService _servicio;

    public TiendaServiceTests()
    {
        _servicio = new TiendaService(_tiendas, _organizaciones);
    }

    private int SembrarOrganizacion(string ruc = "20123456789")
    {
        var organizacion = Organizacion.Crear(ruc, "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);
        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private static CrearTiendaDto Solicitud(string nombre = "Piura Centro")
    {
        return new CrearTiendaDto(nombre, "Av. Grau 123", "073300000", "999888777");
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActiva()
    {
        var organizacionId = SembrarOrganizacion();

        var dto = await _servicio.CrearAsync(organizacionId, Solicitud("  Piura Centro  "));

        Assert.True(dto.Id > 0);
        Assert.Equal(organizacionId, dto.OrganizacionId);
        Assert.Equal("Piura Centro", dto.Nombre);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConOrganizacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(999, Solicitud()));
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("Piura Centro"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud("  piura centro  ")));
    }

    [Fact]
    public async Task Crear_MismoNombreEnOtraOrganizacion_EsPermitido()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("Piura Centro"));

        var dto = await _servicio.CrearAsync(organizacionB, Solicitud("Piura Centro"));

        Assert.True(dto.Id > 0);
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        _tiendas.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(organizacionId, Solicitud()));
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var organizacionId = SembrarOrganizacion();
        var creada = await _servicio.CrearAsync(organizacionId, Solicitud());

        var dto = await _servicio.ObtenerAsync(organizacionId, creada.Id);

        Assert.Equal(creada.Id, dto.Id);
        Assert.Equal("Piura Centro", dto.Nombre);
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
        var creada = await _servicio.CrearAsync(organizacionA, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(organizacionB, creada.Id));
    }

    [Fact]
    public async Task Listar_DevuelveSoloLasTiendasDeLaOrganizacion()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("Piura Centro"));
        await _servicio.CrearAsync(organizacionB, Solicitud("Lima Norte"));

        var resultado = await _servicio.ListarAsync(organizacionA, null);

        Assert.Single(resultado);
        Assert.Equal(organizacionA, resultado[0].OrganizacionId);
    }

    [Fact]
    public async Task Listar_FiltraPorActivo()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("Piura Centro"));
        var segunda = await _servicio.CrearAsync(organizacionId, Solicitud("Piura Open Plaza"));
        await _servicio.DesactivarAsync(organizacionId, segunda.Id);

        Assert.Single(await _servicio.ListarAsync(organizacionId, true));
        var inactivas = await _servicio.ListarAsync(organizacionId, false);
        Assert.Single(inactivas);
        Assert.Equal(segunda.Id, inactivas[0].Id);
    }

    [Fact]
    public async Task Editar_ActualizaDatos()
    {
        var organizacionId = SembrarOrganizacion();
        var creada = await _servicio.CrearAsync(organizacionId, Solicitud());

        var editada = await _servicio.EditarAsync(
            organizacionId, creada.Id, new EditarTiendaDto("Piura Open Plaza", "Nueva Dirección", null, null));

        Assert.Equal("Piura Open Plaza", editada.Nombre);
        Assert.Equal("Nueva Dirección", editada.Direccion);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtraTienda_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("Piura Centro"));
        var segunda = await _servicio.CrearAsync(organizacionId, Solicitud("Piura Open Plaza"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.EditarAsync(
            organizacionId, segunda.Id, new EditarTiendaDto("piura centro", "Dirección", null, null)));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var organizacionId = SembrarOrganizacion();
        var creada = await _servicio.CrearAsync(organizacionId, Solicitud("Piura Centro"));

        var editada = await _servicio.EditarAsync(
            organizacionId, creada.Id, new EditarTiendaDto("Piura Centro", "Otra Dirección", null, null));

        Assert.Equal("Piura Centro", editada.Nombre);
    }

    [Fact]
    public async Task Desactivar_MarcaInactiva()
    {
        var organizacionId = SembrarOrganizacion();
        var creada = await _servicio.CrearAsync(organizacionId, Solicitud());

        await _servicio.DesactivarAsync(organizacionId, creada.Id);

        Assert.Contains(await _servicio.ListarAsync(organizacionId, false), t => t.Id == creada.Id);
    }

    [Fact]
    public async Task Reactivar_MarcaActiva()
    {
        var organizacionId = SembrarOrganizacion();
        var creada = await _servicio.CrearAsync(organizacionId, Solicitud());
        await _servicio.DesactivarAsync(organizacionId, creada.Id);

        await _servicio.ReactivarAsync(organizacionId, creada.Id);

        Assert.Contains(await _servicio.ListarAsync(organizacionId, true), t => t.Id == creada.Id && t.Activo);
    }

    [Fact]
    public async Task Editar_TiendaDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var creada = await _servicio.CrearAsync(organizacionA, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.EditarAsync(
            organizacionB, creada.Id, new EditarTiendaDto("Piura Centro", "Dirección", null, null)));
    }
}
