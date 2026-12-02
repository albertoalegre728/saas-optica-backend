using Optica.Application.Common.Exceptions;
using Optica.Application.TiposUso;
using Optica.Application.TiposUso.DTOs;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class TipoUsoServiceTests
{
    private readonly TipoUsoRepositorioFake _tipos = new();
    private readonly TipoUsoService _servicio;

    public TipoUsoServiceTests()
    {
        _servicio = new TipoUsoService(_tipos);
    }

    [Fact]
    public async Task Crear_ConNombreValido_RegistraActivo()
    {
        var dto = await _servicio.CrearAsync(new CrearTipoUsoDto("  Diario  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Diario", dto.Nombre);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(new CrearTipoUsoDto("Diario"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(new CrearTipoUsoDto("  diario  ")));
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(new CrearTipoUsoDto("   ")));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _tipos.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(new CrearTipoUsoDto("Diario")));
    }

    [Fact]
    public async Task Listar_SinRegistros_DevuelveListaVacia()
    {
        Assert.Empty(await _servicio.ListarAsync(null));
    }

    [Fact]
    public async Task Listar_SinFiltro_DevuelveTodasYFiltraPorEstado()
    {
        var activa = await _servicio.CrearAsync(new CrearTipoUsoDto("Diario"));
        var inactiva = await _servicio.CrearAsync(new CrearTipoUsoDto("Mensual"));
        await _servicio.DesactivarAsync(inactiva.Id);

        Assert.Equal(2, (await _servicio.ListarAsync(null)).Count);
        Assert.Single(await _servicio.ListarAsync(true));
        var soloInactivas = await _servicio.ListarAsync(false);
        Assert.Single(soloInactivas);
        Assert.Equal(inactiva.Id, soloInactivas[0].Id);
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var creada = await _servicio.CrearAsync(new CrearTipoUsoDto("Diario"));

        var dto = await _servicio.ObtenerAsync(creada.Id);

        Assert.Equal(creada.Id, dto.Id);
        Assert.Equal("Diario", dto.Nombre);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Editar_ActualizaElNombre()
    {
        var creada = await _servicio.CrearAsync(new CrearTipoUsoDto("Diario"));

        var editada = await _servicio.EditarAsync(creada.Id, new ActualizarTipoUsoDto("Mensual"));

        Assert.Equal("Mensual", editada.Nombre);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtro_LanzaConflictoException()
    {
        await _servicio.CrearAsync(new CrearTipoUsoDto("Diario"));
        var segunda = await _servicio.CrearAsync(new CrearTipoUsoDto("Mensual"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segunda.Id, new ActualizarTipoUsoDto("diario")));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var creada = await _servicio.CrearAsync(new CrearTipoUsoDto("Diario"));

        var editada = await _servicio.EditarAsync(creada.Id, new ActualizarTipoUsoDto("Diario"));

        Assert.Equal("Diario", editada.Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var creada = await _servicio.CrearAsync(new CrearTipoUsoDto("Diario"));

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.EditarAsync(creada.Id, new ActualizarTipoUsoDto("   ")));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new ActualizarTipoUsoDto("Diario")));
    }

    [Fact]
    public async Task DesactivarYReactivar_CambiaActivo()
    {
        var creada = await _servicio.CrearAsync(new CrearTipoUsoDto("Diario"));

        await _servicio.DesactivarAsync(creada.Id);
        Assert.False((await _servicio.ObtenerAsync(creada.Id)).Activo);

        await _servicio.ReactivarAsync(creada.Id);
        Assert.True((await _servicio.ObtenerAsync(creada.Id)).Activo);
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
