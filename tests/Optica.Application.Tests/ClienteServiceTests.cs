using Optica.Application.Clientes;
using Optica.Application.Clientes.DTOs;
using Optica.Application.Common.Exceptions;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class ClienteServiceTests
{
    private readonly ClienteRepositorioFake _clientes = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly OcupacionRepositorioFake _ocupaciones = new();
    private readonly ClienteService _servicio;

    public ClienteServiceTests()
    {
        _servicio = new ClienteService(_clientes, _organizaciones, _ocupaciones);
    }

    private int SembrarOrganizacion(string ruc = "20123456789")
    {
        var organizacion = Organizacion.Crear(ruc, "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);
        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private int SembrarOcupacion(string nombre = "Abogado", bool activo = true)
    {
        var ocupacion = Ocupacion.Crear(nombre);
        if (!activo)
        {
            ocupacion.Desactivar();
        }

        _ocupaciones.Sembrar(ocupacion);
        return ocupacion.Id;
    }

    private static CrearClienteDto SolicitudNatural(string dni = "12345678", int? ocupacionId = null)
    {
        return new CrearClienteDto(
            TipoCliente.PERSONA_NATURAL, TipoDocumento.DNI, dni,
            "Juan", "Pérez", "Gómez", null, ocupacionId, null, null, null, null, null, null);
    }

    private static CrearClienteDto SolicitudJuridica(string ruc = "20123456789")
    {
        return new CrearClienteDto(
            TipoCliente.PERSONA_JURIDICA, TipoDocumento.RUC, ruc,
            "Ignorado", "Ignorado", "Ignorado", null, null, null,
            "Óptica Central S.A.C.", null, null, null, null);
    }

    [Fact]
    public async Task Crear_PersonaNatural_RegistraActivoYAnulaCamposNoAplicables()
    {
        var organizacionId = SembrarOrganizacion();

        var dto = await _servicio.CrearAsync(organizacionId, SolicitudNatural());

        Assert.True(dto.Id > 0);
        Assert.Equal(organizacionId, dto.OrganizacionId);
        Assert.Equal("Juan", dto.Nombres);
        Assert.Null(dto.RazonSocial);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_PersonaJuridica_RegistraRazonSocial()
    {
        var organizacionId = SembrarOrganizacion();

        var dto = await _servicio.CrearAsync(organizacionId, SolicitudJuridica());

        Assert.Equal("Óptica Central S.A.C.", dto.RazonSocial);
        Assert.Null(dto.Nombres);
    }

    [Fact]
    public async Task Crear_SinTipoCliente_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();
        var solicitud = SolicitudNatural() with { TipoCliente = null };

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(organizacionId, solicitud));
    }

    [Fact]
    public async Task Crear_SinTipoDocumento_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();
        var solicitud = SolicitudNatural() with { TipoDocumento = null };

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(organizacionId, solicitud));
    }

    [Fact]
    public async Task Crear_ConOrganizacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.CrearAsync(999, SolicitudNatural()));
    }

    [Fact]
    public async Task Crear_ConOcupacionInexistente_LanzaNoEncontradoException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.CrearAsync(organizacionId, SolicitudNatural(ocupacionId: 999)));
    }

    [Fact]
    public async Task Crear_ConOcupacionInactiva_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();
        var ocupacionId = SembrarOcupacion(activo: false);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(organizacionId, SolicitudNatural(ocupacionId: ocupacionId)));
    }

    [Fact]
    public async Task Crear_ConOcupacionActiva_EsValido()
    {
        var organizacionId = SembrarOrganizacion();
        var ocupacionId = SembrarOcupacion();

        var dto = await _servicio.CrearAsync(organizacionId, SolicitudNatural(ocupacionId: ocupacionId));

        Assert.Equal(ocupacionId, dto.OcupacionId);
    }

    [Fact]
    public async Task Crear_ConDocumentoDuplicadoEnLaOrganizacion_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, SolicitudNatural());

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(organizacionId, SolicitudNatural()));
    }

    [Fact]
    public async Task Crear_ConMismoDocumentoEnOtraOrganizacion_EsPermitido()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, SolicitudNatural());

        var dto = await _servicio.CrearAsync(organizacionB, SolicitudNatural());

        Assert.True(dto.Id > 0);
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudNatural());

        var dto = await _servicio.ObtenerAsync(organizacionId, creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal("12345678", dto.NumeroDocumento);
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
        var creado = await _servicio.CrearAsync(organizacionA, SolicitudNatural());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(organizacionB, creado.Id));
    }

    [Fact]
    public async Task Listar_DevuelveSoloLosClientesDeLaOrganizacion()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, SolicitudNatural("11111111"));
        await _servicio.CrearAsync(organizacionB, SolicitudNatural("22222222"));

        var resultado = await _servicio.ListarAsync(organizacionA, null);

        Assert.Single(resultado);
        Assert.Equal(organizacionA, resultado[0].OrganizacionId);
    }

    [Fact]
    public async Task Listar_FiltraPorActivo()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, SolicitudNatural("11111111"));
        var segundo = await _servicio.CrearAsync(organizacionId, SolicitudNatural("22222222"));
        await _servicio.DesactivarAsync(organizacionId, segundo.Id);

        Assert.Single(await _servicio.ListarAsync(organizacionId, true));
        var inactivos = await _servicio.ListarAsync(organizacionId, false);
        Assert.Single(inactivos);
        Assert.Equal(segundo.Id, inactivos[0].Id);
    }

    [Fact]
    public async Task Editar_ActualizaDatos()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudNatural());

        var editado = await _servicio.EditarAsync(organizacionId, creado.Id, new EditarClienteDto(
            TipoCliente.PERSONA_NATURAL, TipoDocumento.DNI, "87654321",
            "María", "López", "Díaz", null, null, Sexo.FEMENINO, null, null, null, null, "maria@optica.test"));

        Assert.Equal("María", editado.Nombres);
        Assert.Equal("87654321", editado.NumeroDocumento);
    }

    [Fact]
    public async Task Editar_ConCambioInvalidoDeTipoDocumento_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudNatural());

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.EditarAsync(
            organizacionId, creado.Id, new EditarClienteDto(
                TipoCliente.PERSONA_NATURAL, TipoDocumento.RUC, "20123456789",
                "Juan", "Pérez", "Gómez", null, null, null, null, null, null, null, null)));
    }

    [Fact]
    public async Task Desactivar_MarcaInactivo()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudNatural());

        await _servicio.DesactivarAsync(organizacionId, creado.Id);

        Assert.Contains(await _servicio.ListarAsync(organizacionId, false), c => c.Id == creado.Id);
    }

    [Fact]
    public async Task Reactivar_MarcaActivo()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, SolicitudNatural());
        await _servicio.DesactivarAsync(organizacionId, creado.Id);

        await _servicio.ReactivarAsync(organizacionId, creado.Id);

        Assert.Contains(await _servicio.ListarAsync(organizacionId, true), c => c.Id == creado.Id && c.Activo);
    }

    [Fact]
    public async Task Editar_ClienteDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        var creado = await _servicio.CrearAsync(organizacionA, SolicitudNatural());

        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.EditarAsync(
            organizacionB, creado.Id, new EditarClienteDto(
                TipoCliente.PERSONA_NATURAL, TipoDocumento.DNI, "12345678",
                "Juan", "Pérez", "Gómez", null, null, null, null, null, null, null, null)));
    }
}
