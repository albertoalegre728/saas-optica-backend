using Optica.Application.Common.Exceptions;
using Optica.Application.FocalidadesLuna;
using Optica.Application.FocalidadesLuna.DTOs;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class FocalidadLunaServiceTests
{
    private readonly FocalidadLunaRepositorioFake _focalidades = new();
    private readonly FocalidadLunaService _servicio;

    public FocalidadLunaServiceTests()
    {
        _servicio = new FocalidadLunaService(_focalidades);
    }

    private static CrearFocalidadLunaDto Solicitud(string nombre = "Monofocal")
    {
        return new CrearFocalidadLunaDto(nombre, "Focalidad única");
    }

    [Fact]
    public async Task Crear_ConDatosValidos_RegistraActiva()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Monofocal  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Monofocal", dto.Nombre);
        Assert.Equal("Focalidad única", dto.Descripcion);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConDescripcionVacia_LaDejaNula()
    {
        var dto = await _servicio.CrearAsync(new CrearFocalidadLunaDto("Monofocal", "   "));

        Assert.Null(dto.Descripcion);
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Monofocal"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("  MONOFOCAL  ")));
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(Solicitud("   ")));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _focalidades.SimularConflictoDeUnicidadAlGuardar = true;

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
        var activa = await _servicio.CrearAsync(Solicitud("Monofocal"));
        var inactiva = await _servicio.CrearAsync(Solicitud("Bifocal"));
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
        Assert.Equal("Monofocal", dto.Nombre);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Editar_ActualizaNombreYDescripcion()
    {
        var creada = await _servicio.CrearAsync(Solicitud());

        var editada = await _servicio.EditarAsync(creada.Id, new ActualizarFocalidadLunaDto("Bifocal", null));

        Assert.Equal("Bifocal", editada.Nombre);
        Assert.Null(editada.Descripcion);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtra_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Monofocal"));
        var segunda = await _servicio.CrearAsync(Solicitud("Bifocal"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segunda.Id, new ActualizarFocalidadLunaDto("monofocal", null)));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var creada = await _servicio.CrearAsync(Solicitud("Monofocal"));

        var editada = await _servicio.EditarAsync(creada.Id, new ActualizarFocalidadLunaDto("Monofocal", "Otra"));

        Assert.Equal("Monofocal", editada.Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var creada = await _servicio.CrearAsync(Solicitud());

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.EditarAsync(creada.Id, new ActualizarFocalidadLunaDto("   ", null)));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new ActualizarFocalidadLunaDto("Monofocal", null)));
    }

    [Fact]
    public async Task DesactivarYReactivar_CambiaActivo()
    {
        var creada = await _servicio.CrearAsync(Solicitud());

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
