using Optica.Application.Common.Exceptions;
using Optica.Application.Trabajadores;
using Optica.Application.Trabajadores.DTOs;
using Optica.Application.Usuarios;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class TrabajadorServiceTests
{
    private readonly TrabajadorRepositorioFake _trabajadores = new();
    private readonly OrganizacionRepositorioFake _organizaciones = new();
    private readonly UsuarioRepositorioFake _usuarios = new();
    private readonly TrabajadorService _servicio;

    private int _contador;

    public TrabajadorServiceTests()
    {
        _servicio = new TrabajadorService(_trabajadores, _organizaciones, _usuarios);
    }

    private int SembrarOrganizacion(string ruc = "20123456789")
    {
        var organizacion = Organizacion.Crear(ruc, "Óptica Central", "Dirección", null, null, DateTimeOffset.UtcNow);
        _organizaciones.Sembrar(organizacion);
        return organizacion.Id;
    }

    private Usuario SembrarUsuario(int organizacionId)
    {
        _contador++;
        var usuario = Usuario.Crear(
            organizacionId, $"user{_contador}", $"user{_contador}@optica.test", "hash", "Nombre", DateTimeOffset.UtcNow);
        _usuarios.Sembrar(usuario);
        return usuario;
    }

    private static CrearTrabajadorDto Solicitud(string documento = "45568554")
    {
        return new CrearTrabajadorDto(
            TipoDocumentoTrabajador.DNI, documento, "Juan", "Pérez", "Gómez",
            new DateOnly(1990, 5, 20), "Av. Grau 123", "073300000", "999888777",
            "juan@optica.test", "Vendedor", Sexo.MASCULINO, new DateOnly(2024, 1, 15));
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActivo()
    {
        var organizacionId = SembrarOrganizacion();

        var dto = await _servicio.CrearAsync(organizacionId, Solicitud());

        Assert.True(dto.Id > 0);
        Assert.Equal(organizacionId, dto.OrganizacionId);
        Assert.True(dto.Activo);
        Assert.Null(dto.FechaCese);
        Assert.Null(dto.UsuarioId);
    }

    [Fact]
    public async Task Crear_ConOrganizacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(999, Solicitud()));
    }

    [Fact]
    public async Task Crear_ConDocumentoDuplicado_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("45568554"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(organizacionId, Solicitud("  45568554  ")));
    }

    [Fact]
    public async Task Crear_MismoDocumentoEnOtraOrganizacion_EsPermitido()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("45568554"));

        var dto = await _servicio.CrearAsync(organizacionB, Solicitud("45568554"));

        Assert.True(dto.Id > 0);
    }

    [Fact]
    public async Task Crear_ConDniInvalido_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(organizacionId, Solicitud("123")));
    }

    [Fact]
    public async Task Crear_SinTipoDocumento_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud() with { TipoDocumento = null }));
    }

    [Fact]
    public async Task Crear_SinFechaIngreso_LanzaReglaDeDominioException()
    {
        var organizacionId = SembrarOrganizacion();

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(organizacionId, Solicitud() with { FechaIngreso = null }));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        _trabajadores.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(organizacionId, Solicitud()));
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        var dto = await _servicio.ObtenerAsync(organizacionId, creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal("45568554", dto.NumeroDocumento);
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
    public async Task Listar_DevuelveSoloLosTrabajadoresDeLaOrganizacionYFiltraPorEstado()
    {
        var organizacionA = SembrarOrganizacion("20123456789");
        var organizacionB = SembrarOrganizacion("20999999999");
        await _servicio.CrearAsync(organizacionA, Solicitud("11111111"));
        var segundo = await _servicio.CrearAsync(organizacionA, Solicitud("22222222"));
        await _servicio.CrearAsync(organizacionB, Solicitud("11111111"));
        await _servicio.DesactivarAsync(organizacionA, segundo.Id, new DateOnly(2026, 6, 30));

        Assert.Equal(2, (await _servicio.ListarAsync(organizacionA, null)).Count);
        Assert.Single(await _servicio.ListarAsync(organizacionA, true));
        Assert.Single(await _servicio.ListarAsync(organizacionA, false));
    }

    [Fact]
    public async Task Editar_ActualizaDatos()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        var editado = await _servicio.EditarAsync(organizacionId, creado.Id, new EditarTrabajadorDto(
            TipoDocumentoTrabajador.DNI, "87654321", "María", "López", "Díaz", null, null, null, null, null,
            "Supervisor", Sexo.FEMENINO, new DateOnly(2024, 2, 1)));

        Assert.Equal("87654321", editado.NumeroDocumento);
        Assert.Equal("Supervisor", editado.Cargo);
    }

    [Fact]
    public async Task Editar_AUnDocumentoDeOtroTrabajador_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        await _servicio.CrearAsync(organizacionId, Solicitud("11111111"));
        var segundo = await _servicio.CrearAsync(organizacionId, Solicitud("22222222"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.EditarAsync(organizacionId, segundo.Id,
            new EditarTrabajadorDto(TipoDocumentoTrabajador.DNI, "11111111", "Juan", "Pérez", "Gómez", null, null, null, null, null, "Vendedor", null, new DateOnly(2024, 1, 15))));
    }

    [Fact]
    public async Task Desactivar_SinFecha_UsaLaFechaActual()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        await _servicio.DesactivarAsync(organizacionId, creado.Id, null);

        var dto = await _servicio.ObtenerAsync(organizacionId, creado.Id);
        Assert.False(dto.Activo);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), dto.FechaCese);
    }

    [Fact]
    public async Task Desactivar_ConFecha_RegistraLaFechaIndicada()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        await _servicio.DesactivarAsync(organizacionId, creado.Id, new DateOnly(2026, 3, 15));

        Assert.Equal(new DateOnly(2026, 3, 15), (await _servicio.ObtenerAsync(organizacionId, creado.Id)).FechaCese);
    }

    [Fact]
    public async Task Reactivar_LimpiaLaFechaCese()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());
        await _servicio.DesactivarAsync(organizacionId, creado.Id, new DateOnly(2026, 3, 15));

        await _servicio.ReactivarAsync(organizacionId, creado.Id);

        var dto = await _servicio.ObtenerAsync(organizacionId, creado.Id);
        Assert.True(dto.Activo);
        Assert.Null(dto.FechaCese);
    }

    [Fact]
    public async Task AsociarUsuario_ConUsuarioDeLaMismaOrganizacion_EsValido()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());
        var usuario = SembrarUsuario(organizacionId);

        var dto = await _servicio.AsociarUsuarioAsync(organizacionId, creado.Id, usuario.Id);

        Assert.Equal(usuario.Id, dto.UsuarioId);
    }

    [Fact]
    public async Task AsociarUsuario_ConUsuarioInexistente_LanzaNoEncontradoException()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.AsociarUsuarioAsync(organizacionId, creado.Id, 999));
    }

    [Fact]
    public async Task AsociarUsuario_YaAsociadoAOtroTrabajador_LanzaConflictoException()
    {
        var organizacionId = SembrarOrganizacion();
        var primero = await _servicio.CrearAsync(organizacionId, Solicitud("11111111"));
        var segundo = await _servicio.CrearAsync(organizacionId, Solicitud("22222222"));
        var usuario = SembrarUsuario(organizacionId);
        await _servicio.AsociarUsuarioAsync(organizacionId, primero.Id, usuario.Id);

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.AsociarUsuarioAsync(organizacionId, segundo.Id, usuario.Id));
    }

    [Fact]
    public async Task DesasociarUsuario_QuitaLaRelacion()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());
        var usuario = SembrarUsuario(organizacionId);
        await _servicio.AsociarUsuarioAsync(organizacionId, creado.Id, usuario.Id);

        await _servicio.DesasociarUsuarioAsync(organizacionId, creado.Id);

        Assert.Null((await _servicio.ObtenerAsync(organizacionId, creado.Id)).UsuarioId);
    }

    [Fact]
    public async Task DesasociarUsuario_SinAsociacion_LanzaNoEncontradoException()
    {
        var organizacionId = SembrarOrganizacion();
        var creado = await _servicio.CrearAsync(organizacionId, Solicitud());

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.DesasociarUsuarioAsync(organizacionId, creado.Id));
    }
}
