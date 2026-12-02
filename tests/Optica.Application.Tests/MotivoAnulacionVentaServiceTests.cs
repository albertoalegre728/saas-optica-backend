using Optica.Application.Common.Exceptions;
using Optica.Application.MotivosAnulacionVenta;
using Optica.Application.MotivosAnulacionVenta.DTOs;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class MotivoAnulacionVentaServiceTests
{
    private readonly MotivoAnulacionVentaRepositorioFake _motivos = new();
    private readonly MotivoAnulacionVentaService _servicio;

    public MotivoAnulacionVentaServiceTests()
    {
        _servicio = new MotivoAnulacionVentaService(_motivos);
    }

    private static CrearMotivoAnulacionVentaDto Solicitud(string nombre = "Error de cobro")
    {
        return new CrearMotivoAnulacionVentaDto(nombre);
    }

    [Fact]
    public async Task Crear_ConNombreValido_NormalizaYActiva()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Error de cobro  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Error de cobro", dto.Nombre);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Error de cobro"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud("  ERROR DE COBRO  ")));
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoDeMotivoInactivo_LanzaConflictoException()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Error de cobro"));
        await _servicio.DesactivarAsync(creado.Id);

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud("error de cobro")));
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
        _motivos.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud()));
    }

    [Fact]
    public async Task Listar_FiltraPorEstado()
    {
        var activo = await _servicio.CrearAsync(Solicitud("Error de cobro"));
        var inactivo = await _servicio.CrearAsync(Solicitud("Duplicado"));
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
        var creado = await _servicio.CrearAsync(Solicitud("Error de cobro"));
        await _servicio.DesactivarAsync(creado.Id);

        var editado = await _servicio.EditarAsync(
            creado.Id, new EditarMotivoAnulacionVentaDto("  Otro motivo  "));

        Assert.Equal("Otro motivo", editado.Nombre);
        Assert.False(editado.Activo);
        Assert.Equal(creado.FechaCreacion, editado.FechaCreacion);
    }

    [Fact]
    public async Task Editar_ConservandoElMismoNombre_EsPermitido()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Error de cobro"));

        var editado = await _servicio.EditarAsync(
            creado.Id, new EditarMotivoAnulacionVentaDto("error de cobro"));

        Assert.Equal("error de cobro", editado.Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreDeOtro_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Error de cobro"));
        var segundo = await _servicio.CrearAsync(Solicitud("Duplicado"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(
                segundo.Id, new EditarMotivoAnulacionVentaDto("ERROR DE COBRO")));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(
                999, new EditarMotivoAnulacionVentaDto("Error de cobro")));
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
