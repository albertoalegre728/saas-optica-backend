using Optica.Application.Common.Exceptions;
using Optica.Application.MaterialesLuna;
using Optica.Application.MaterialesLuna.DTOs;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class MaterialLunaServiceTests
{
    private readonly MaterialLunaRepositorioFake _materiales = new();
    private readonly MaterialLunaService _servicio;

    public MaterialLunaServiceTests()
    {
        _servicio = new MaterialLunaService(_materiales);
    }

    private static CrearMaterialLunaDto Solicitud(string nombre = "Policarbonato")
    {
        return new CrearMaterialLunaDto(nombre, "Material liviano");
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActivo()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Policarbonato  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Policarbonato", dto.Nombre);
        Assert.Equal("Material liviano", dto.Descripcion);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConDescripcionVacia_LaDejaNula()
    {
        var dto = await _servicio.CrearAsync(new CrearMaterialLunaDto("Policarbonato", "   "));

        Assert.Null(dto.Descripcion);
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Policarbonato"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("  POLICARBONATO  ")));
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(Solicitud("   ")));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _materiales.SimularConflictoDeUnicidadAlGuardar = true;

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
        var activo = await _servicio.CrearAsync(Solicitud("Policarbonato"));
        var inactivo = await _servicio.CrearAsync(Solicitud("Mineral"));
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
        Assert.Equal("Policarbonato", dto.Nombre);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Editar_ActualizaNombreYDescripcionSinCambiarEstadoNiFecha()
    {
        var creado = await _servicio.CrearAsync(Solicitud());
        await _servicio.DesactivarAsync(creado.Id);

        var editado = await _servicio.EditarAsync(creado.Id, new ActualizarMaterialLunaDto("Mineral", null));

        Assert.Equal("Mineral", editado.Nombre);
        Assert.Null(editado.Descripcion);
        Assert.False(editado.Activo);
        Assert.Equal(creado.FechaCreacion, editado.FechaCreacion);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtro_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Policarbonato"));
        var segundo = await _servicio.CrearAsync(Solicitud("Mineral"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segundo.Id, new ActualizarMaterialLunaDto("policarbonato", null)));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Policarbonato"));

        var editado = await _servicio.EditarAsync(creado.Id, new ActualizarMaterialLunaDto("Policarbonato", "Otra"));

        Assert.Equal("Policarbonato", editado.Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var creado = await _servicio.CrearAsync(Solicitud());

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.EditarAsync(creado.Id, new ActualizarMaterialLunaDto("   ", null)));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new ActualizarMaterialLunaDto("Policarbonato", null)));
    }

    [Fact]
    public async Task DesactivarYReactivar_CambiaActivoSinCambiarFecha()
    {
        var creado = await _servicio.CrearAsync(Solicitud());

        await _servicio.DesactivarAsync(creado.Id);
        var desactivado = await _servicio.ObtenerAsync(creado.Id);
        Assert.False(desactivado.Activo);
        Assert.Equal(creado.FechaCreacion, desactivado.FechaCreacion);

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
