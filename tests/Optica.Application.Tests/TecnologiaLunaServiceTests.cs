using Optica.Application.Common.Exceptions;
using Optica.Application.TecnologiasLuna;
using Optica.Application.TecnologiasLuna.DTOs;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class TecnologiaLunaServiceTests
{
    private readonly TecnologiaLunaRepositorioFake _tecnologias = new();
    private readonly TecnologiaLunaService _servicio;

    public TecnologiaLunaServiceTests()
    {
        _servicio = new TecnologiaLunaService(_tecnologias);
    }

    private static CrearTecnologiaLunaDto Solicitud(string nombre = "Antirreflejo")
    {
        return new CrearTecnologiaLunaDto(nombre, "Recubrimiento");
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActiva()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Antirreflejo  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Antirreflejo", dto.Nombre);
        Assert.Equal("Recubrimiento", dto.Descripcion);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConDescripcionVacia_LaDejaNula()
    {
        var dto = await _servicio.CrearAsync(new CrearTecnologiaLunaDto("Antirreflejo", "   "));

        Assert.Null(dto.Descripcion);
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Fotocromática"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("fotocromática")));
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(Solicitud("   ")));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _tecnologias.SimularConflictoDeUnicidadAlGuardar = true;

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
        var activa = await _servicio.CrearAsync(Solicitud("Antirreflejo"));
        var inactiva = await _servicio.CrearAsync(Solicitud("Fotocromática"));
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
        var creada = await _servicio.CrearAsync(Solicitud());

        var dto = await _servicio.ObtenerAsync(creada.Id);

        Assert.Equal(creada.Id, dto.Id);
        Assert.Equal("Antirreflejo", dto.Nombre);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Editar_ActualizaNombreYDescripcionSinCambiarEstadoNiFecha()
    {
        var creada = await _servicio.CrearAsync(Solicitud());
        await _servicio.DesactivarAsync(creada.Id);

        var editada = await _servicio.EditarAsync(creada.Id, new ActualizarTecnologiaLunaDto("Blue cut", null));

        Assert.Equal("Blue cut", editada.Nombre);
        Assert.Null(editada.Descripcion);
        Assert.False(editada.Activo);
        Assert.Equal(creada.FechaCreacion, editada.FechaCreacion);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtra_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Fotocromática"));
        var segunda = await _servicio.CrearAsync(Solicitud("Blue cut"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segunda.Id, new ActualizarTecnologiaLunaDto("fotocromática", null)));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var creada = await _servicio.CrearAsync(Solicitud("Antirreflejo"));

        var editada = await _servicio.EditarAsync(creada.Id, new ActualizarTecnologiaLunaDto("Antirreflejo", "Otra"));

        Assert.Equal("Antirreflejo", editada.Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var creada = await _servicio.CrearAsync(Solicitud());

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.EditarAsync(creada.Id, new ActualizarTecnologiaLunaDto("   ", null)));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new ActualizarTecnologiaLunaDto("Antirreflejo", null)));
    }

    [Fact]
    public async Task DesactivarYReactivar_CambiaActivoSinCambiarFecha()
    {
        var creada = await _servicio.CrearAsync(Solicitud());

        await _servicio.DesactivarAsync(creada.Id);
        var desactivada = await _servicio.ObtenerAsync(creada.Id);
        Assert.False(desactivada.Activo);
        Assert.Equal(creada.FechaCreacion, desactivada.FechaCreacion);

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
