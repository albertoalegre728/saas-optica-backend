using Optica.Application.Common.Exceptions;
using Optica.Application.TratamientosLuna;
using Optica.Application.TratamientosLuna.DTOs;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class TratamientoLunaServiceTests
{
    private readonly TratamientoLunaRepositorioFake _tratamientos = new();
    private readonly TratamientoLunaService _servicio;

    public TratamientoLunaServiceTests()
    {
        _servicio = new TratamientoLunaService(_tratamientos);
    }

    private static CrearTratamientoLunaDto Solicitud(string nombre = "Antirreflejante")
    {
        return new CrearTratamientoLunaDto(nombre, "Tratamiento estándar");
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActivo()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Antirreflejante  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Antirreflejante", dto.Nombre);
        Assert.Equal("Tratamiento estándar", dto.Descripcion);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConDescripcionVacia_LaDejaNula()
    {
        var dto = await _servicio.CrearAsync(new CrearTratamientoLunaDto("Antirreflejante", "   "));

        Assert.Null(dto.Descripcion);
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Antirreflejante"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("  ANTIRREFLEJANTE  ")));
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(Solicitud("   ")));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _tratamientos.SimularConflictoDeUnicidadAlGuardar = true;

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
        var activo = await _servicio.CrearAsync(Solicitud("Antirreflejante"));
        var inactivo = await _servicio.CrearAsync(Solicitud("Blue cut"));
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
        Assert.Equal("Antirreflejante", dto.Nombre);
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

        var editado = await _servicio.EditarAsync(creado.Id, new ActualizarTratamientoLunaDto("Blue cut", null));

        Assert.Equal("Blue cut", editado.Nombre);
        Assert.Null(editado.Descripcion);
        Assert.False(editado.Activo);
        Assert.Equal(creado.FechaCreacion, editado.FechaCreacion);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtro_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Antirreflejante"));
        var segundo = await _servicio.CrearAsync(Solicitud("Blue cut"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segundo.Id, new ActualizarTratamientoLunaDto("antirreflejante", null)));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var creado = await _servicio.CrearAsync(Solicitud("Antirreflejante"));

        var editado = await _servicio.EditarAsync(creado.Id, new ActualizarTratamientoLunaDto("Antirreflejante", "Otra"));

        Assert.Equal("Antirreflejante", editado.Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var creado = await _servicio.CrearAsync(Solicitud());

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.EditarAsync(creado.Id, new ActualizarTratamientoLunaDto("   ", null)));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new ActualizarTratamientoLunaDto("Antirreflejante", null)));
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
