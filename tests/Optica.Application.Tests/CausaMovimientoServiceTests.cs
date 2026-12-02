using Optica.Application.CausasMovimiento;
using Optica.Application.CausasMovimiento.DTOs;
using Optica.Application.Common.Exceptions;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class CausaMovimientoServiceTests
{
    private readonly CausaMovimientoRepositorioFake _causas = new();
    private readonly CausaMovimientoService _servicio;

    public CausaMovimientoServiceTests()
    {
        _servicio = new CausaMovimientoService(_causas);
    }

    private static CrearCausaMovimientoDto Solicitud(string descripcion = "Compra directa")
    {
        return new CrearCausaMovimientoDto(descripcion);
    }

    [Fact]
    public async Task Crear_ConDescripcionValida_NormalizaYActiva()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Compra directa  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("COMPRA DIRECTA", dto.Descripcion);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConDescripcionDuplicadaNormalizada_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Compra directa"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud("  compra directa  ")));
    }

    [Fact]
    public async Task Crear_ConDescripcionDuplicadaDeCausaInactiva_LanzaConflictoException()
    {
        var creada = await _servicio.CrearAsync(Solicitud("Compra directa"));
        await _servicio.DesactivarAsync(creada.Id);

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud("COMPRA DIRECTA")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Crear_ConDescripcionVacia_LanzaReglaDeDominioException(string descripcion)
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(Solicitud(descripcion)));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _causas.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(Solicitud()));
    }

    [Fact]
    public async Task Listar_FiltraPorEstado()
    {
        var activa = await _servicio.CrearAsync(Solicitud("Compra directa"));
        var inactiva = await _servicio.CrearAsync(Solicitud("Merma"));
        await _servicio.DesactivarAsync(inactiva.Id);

        Assert.Equal(2, (await _servicio.ListarAsync(null)).Count);
        Assert.Single(await _servicio.ListarAsync(true));
        var inactivas = await _servicio.ListarAsync(false);
        Assert.Single(inactivas);
        Assert.Equal(inactiva.Id, inactivas[0].Id);
        Assert.Equal(activa.Id, (await _servicio.ListarAsync(true))[0].Id);
    }

    [Fact]
    public async Task Obtener_ExistenteEInexistente()
    {
        var creada = await _servicio.CrearAsync(Solicitud());

        Assert.Equal(creada.Id, (await _servicio.ObtenerAsync(creada.Id)).Id);
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Editar_NormalizaYConservaEstado()
    {
        var creada = await _servicio.CrearAsync(Solicitud());
        await _servicio.DesactivarAsync(creada.Id);

        var editada = await _servicio.EditarAsync(
            creada.Id, new EditarCausaMovimientoDto("  venta de productos  "));

        Assert.Equal("VENTA DE PRODUCTOS", editada.Descripcion);
        Assert.False(editada.Activo);
    }

    [Fact]
    public async Task Editar_ConservandoLaMismaDescripcion_EsPermitido()
    {
        var creada = await _servicio.CrearAsync(Solicitud("Compra directa"));

        var editada = await _servicio.EditarAsync(
            creada.Id, new EditarCausaMovimientoDto("compra directa"));

        Assert.Equal("COMPRA DIRECTA", editada.Descripcion);
    }

    [Fact]
    public async Task Editar_ConDescripcionDeOtraCausa_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Compra directa"));
        var segunda = await _servicio.CrearAsync(Solicitud("Merma"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(
                segunda.Id, new EditarCausaMovimientoDto("compra directa")));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new EditarCausaMovimientoDto("Compra directa")));
    }

    [Fact]
    public async Task DesactivarYReactivar_SonIdempotentes()
    {
        var creada = await _servicio.CrearAsync(Solicitud());

        await _servicio.DesactivarAsync(creada.Id);
        await _servicio.DesactivarAsync(creada.Id);
        Assert.False((await _servicio.ObtenerAsync(creada.Id)).Activo);

        await _servicio.ReactivarAsync(creada.Id);
        await _servicio.ReactivarAsync(creada.Id);
        Assert.True((await _servicio.ObtenerAsync(creada.Id)).Activo);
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
