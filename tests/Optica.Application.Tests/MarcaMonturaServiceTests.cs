using Optica.Application.Common.Exceptions;
using Optica.Application.MarcasMontura;
using Optica.Application.MarcasMontura.DTOs;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class MarcaMonturaServiceTests
{
    private readonly MarcaMonturaRepositorioFake _marcas = new();
    private readonly MarcaMonturaService _servicio;

    public MarcaMonturaServiceTests()
    {
        _servicio = new MarcaMonturaService(_marcas);
    }

    private static CrearMarcaMonturaDto Solicitud(string nombre = "Ray-Ban")
    {
        return new CrearMarcaMonturaDto(nombre);
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActivo()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Ray-Ban  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Ray-Ban", dto.Nombre);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Ray-Ban"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("  ray-ban  ")));
    }

    [Fact]
    public async Task Crear_ConNombreDeUnaMarcaInactiva_LanzaConflictoException()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Ray-Ban"));
        await _servicio.DesactivarAsync(creado.Id);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("ray-ban")));
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(Solicitud("   ")));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _marcas.SimularConflictoDeUnicidadAlGuardar = true;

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
        var activo = await _servicio.CrearAsync(Solicitud("Ray-Ban"));
        var inactivo = await _servicio.CrearAsync(Solicitud("Oakley"));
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
        Assert.Equal("Ray-Ban", dto.Nombre);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Editar_ActualizaNombreSinCambiarEstadoNiFecha()
    {
        var creado = await _servicio.CrearAsync(Solicitud());
        await _servicio.DesactivarAsync(creado.Id);

        var editado = await _servicio.EditarAsync(creado.Id, new ActualizarMarcaMonturaDto("Oakley"));

        Assert.Equal("Oakley", editado.Nombre);
        Assert.False(editado.Activo);
        Assert.Equal(creado.FechaCreacion, editado.FechaCreacion);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtro_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Ray-Ban"));
        var segundo = await _servicio.CrearAsync(Solicitud("Oakley"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segundo.Id, new ActualizarMarcaMonturaDto("ray-ban")));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Ray-Ban"));

        var editado = await _servicio.EditarAsync(creado.Id, new ActualizarMarcaMonturaDto("Ray-Ban"));

        Assert.Equal("Ray-Ban", editado.Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var creado = await _servicio.CrearAsync(Solicitud());

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.EditarAsync(creado.Id, new ActualizarMarcaMonturaDto("   ")));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new ActualizarMarcaMonturaDto("Ray-Ban")));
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
