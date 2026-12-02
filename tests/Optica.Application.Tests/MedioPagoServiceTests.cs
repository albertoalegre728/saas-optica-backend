using Optica.Application.Common.Exceptions;
using Optica.Application.MediosPago;
using Optica.Application.MediosPago.DTOs;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class MedioPagoServiceTests
{
    private readonly MedioPagoRepositorioFake _medios = new();
    private readonly MedioPagoService _servicio;

    public MedioPagoServiceTests()
    {
        _servicio = new MedioPagoService(_medios);
    }

    private static CrearMedioPagoDto Solicitud(string nombre = "Efectivo")
    {
        return new CrearMedioPagoDto(nombre);
    }

    [Fact]
    public async Task Crear_ConNombreValido_NormalizaYActiva()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Visa Debito  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Visa Debito", dto.Nombre);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Efectivo"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud("  EFECTIVO  ")));
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoDeMedioInactivo_LanzaConflictoException()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Efectivo"));
        await _servicio.DesactivarAsync(creado.Id);

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud("efectivo")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException(string nombre)
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(Solicitud(nombre)));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _medios.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud()));
    }

    [Fact]
    public async Task Listar_FiltraPorEstado()
    {
        var activo = await _servicio.CrearAsync(Solicitud("Efectivo"));
        var inactivo = await _servicio.CrearAsync(Solicitud("Yape"));
        await _servicio.DesactivarAsync(inactivo.Id);

        Assert.Equal(2, (await _servicio.ListarAsync(null)).Count);
        Assert.Single(await _servicio.ListarAsync(true));
        var inactivos = await _servicio.ListarAsync(false);
        Assert.Single(inactivos);
        Assert.Equal(inactivo.Id, inactivos[0].Id);
        Assert.Equal(activo.Id, (await _servicio.ListarAsync(true))[0].Id);
    }

    [Fact]
    public async Task Obtener_ExistenteEInexistente()
    {
        var creado = await _servicio.CrearAsync(Solicitud());

        Assert.Equal(creado.Id, (await _servicio.ObtenerAsync(creado.Id)).Id);
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Editar_ConservaEstadoYFecha()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Efectivo"));
        await _servicio.DesactivarAsync(creado.Id);

        var editado = await _servicio.EditarAsync(
            creado.Id, new EditarMedioPagoDto("  Caja  "));

        Assert.Equal("Caja", editado.Nombre);
        Assert.False(editado.Activo);
        Assert.Equal(creado.FechaCreacion, editado.FechaCreacion);
    }

    [Fact]
    public async Task Editar_ConservandoElMismoNombre_EsPermitido()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Efectivo"));

        var editado = await _servicio.EditarAsync(
            creado.Id, new EditarMedioPagoDto("efectivo"));

        Assert.Equal("efectivo", editado.Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreDeOtro_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Efectivo"));
        var segundo = await _servicio.CrearAsync(Solicitud("Yape"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(
                segundo.Id, new EditarMedioPagoDto("EFECTIVO")));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new EditarMedioPagoDto("Efectivo")));
    }

    [Fact]
    public async Task DesactivarYReactivar_SonIdempotentes()
    {
        var creado = await _servicio.CrearAsync(Solicitud());

        await _servicio.DesactivarAsync(creado.Id);
        await _servicio.DesactivarAsync(creado.Id);
        Assert.False((await _servicio.ObtenerAsync(creado.Id)).Activo);

        await _servicio.ReactivarAsync(creado.Id);
        await _servicio.ReactivarAsync(creado.Id);
        Assert.True((await _servicio.ObtenerAsync(creado.Id)).Activo);
    }

    [Fact]
    public async Task Desactivar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.DesactivarAsync(999));
    }

    [Fact]
    public async Task Reactivar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ReactivarAsync(999));
    }
}

public class MedioPagoSeederTests
{
    [Fact]
    public async Task Sembrar_InsertaLosTreceYEsIdempotente()
    {
        var repositorio = new MedioPagoRepositorioFake();
        var seeder = new MedioPagoSeeder(repositorio);

        var agregados = await seeder.SembrarAsync();
        var segundo = await seeder.SembrarAsync();

        Assert.Equal(13, agregados);
        Assert.Equal(0, segundo);
        Assert.Equal(13, repositorio.Todos.Count);

        foreach (var nombre in MedioPagoSeeder.NombresIniciales)
        {
            Assert.Single(repositorio.Todos, m =>
                m.Nombre.Equals(nombre, StringComparison.OrdinalIgnoreCase));
        }
    }
}
