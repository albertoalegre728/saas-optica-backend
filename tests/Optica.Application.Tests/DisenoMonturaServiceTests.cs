using Optica.Application.Common.Exceptions;
using Optica.Application.DisenosMontura;
using Optica.Application.DisenosMontura.DTOs;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class DisenoMonturaServiceTests
{
    private readonly DisenoMonturaRepositorioFake _disenos = new();
    private readonly DisenoMonturaService _servicio;

    public DisenoMonturaServiceTests()
    {
        _servicio = new DisenoMonturaService(_disenos);
    }

    private static CrearDisenoMonturaDto Solicitud(string descripcion = "Redondo")
    {
        return new CrearDisenoMonturaDto(descripcion);
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActivo()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Redondo  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Redondo", dto.Descripcion);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConDescripcionDuplicadaCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Redondo"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("  redondo  ")));
    }

    [Fact]
    public async Task Crear_ConDescripcionDeUnDisenoInactivo_LanzaConflictoException()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Redondo"));
        await _servicio.DesactivarAsync(creado.Id);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("redondo")));
    }

    [Fact]
    public async Task Crear_ConDescripcionVacia_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(Solicitud("   ")));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _disenos.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud()));
    }

    [Fact]
    public async Task Listar_SinRegistros_DevuelveListaVacia()
    {
        Assert.Empty(await _servicio.ListarAsync(null));
    }

    [Fact]
    public async Task Listar_SinFiltro_DevuelveTodasYFiltraPorEstado()
    {
        var activo = await _servicio.CrearAsync(Solicitud("Redondo"));
        var inactivo = await _servicio.CrearAsync(Solicitud("Cuadrado"));
        await _servicio.DesactivarAsync(inactivo.Id);

        Assert.Equal(2, (await _servicio.ListarAsync(null)).Count);
        Assert.Single(await _servicio.ListarAsync(true));
        var soloInactivos = await _servicio.ListarAsync(false);
        Assert.Single(soloInactivos);
        Assert.Equal(inactivo.Id, soloInactivos[0].Id);
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var creado = await _servicio.CrearAsync(Solicitud());

        var dto = await _servicio.ObtenerAsync(creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal("Redondo", dto.Descripcion);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Editar_ActualizaDescripcionSinCambiarEstadoNiFecha()
    {
        var creado = await _servicio.CrearAsync(Solicitud());
        await _servicio.DesactivarAsync(creado.Id);

        var editado = await _servicio.EditarAsync(creado.Id, new ActualizarDisenoMonturaDto("Cuadrado"));

        Assert.Equal("Cuadrado", editado.Descripcion);
        Assert.False(editado.Activo);
        Assert.Equal(creado.FechaCreacion, editado.FechaCreacion);
    }

    [Fact]
    public async Task Editar_AUnaDescripcionDeOtro_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Redondo"));
        var segundo = await _servicio.CrearAsync(Solicitud("Cuadrado"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segundo.Id, new ActualizarDisenoMonturaDto("redondo")));
    }

    [Fact]
    public async Task Editar_ConLaMismaDescripcion_NoGeneraConflicto()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Redondo"));

        var editado = await _servicio.EditarAsync(creado.Id, new ActualizarDisenoMonturaDto("Redondo"));

        Assert.Equal("Redondo", editado.Descripcion);
    }

    [Fact]
    public async Task Editar_ConDescripcionVacia_LanzaReglaDeDominioException()
    {
        var creado = await _servicio.CrearAsync(Solicitud());

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.EditarAsync(creado.Id, new ActualizarDisenoMonturaDto("   ")));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new ActualizarDisenoMonturaDto("Redondo")));
    }

    [Fact]
    public async Task DesactivarYReactivar_SonIdempotentesYSinCambiarFecha()
    {
        var creado = await _servicio.CrearAsync(Solicitud());

        await _servicio.DesactivarAsync(creado.Id);
        await _servicio.DesactivarAsync(creado.Id);
        var desactivado = await _servicio.ObtenerAsync(creado.Id);
        Assert.False(desactivado.Activo);
        Assert.Equal(creado.FechaCreacion, desactivado.FechaCreacion);

        await _servicio.ReactivarAsync(creado.Id);
        await _servicio.ReactivarAsync(creado.Id);
        Assert.True((await _servicio.ObtenerAsync(creado.Id)).Activo);
    }

    [Fact]
    public async Task Desactivar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.DesactivarAsync(999));
    }

    [Fact]
    public async Task Reactivar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ReactivarAsync(999));
    }
}
