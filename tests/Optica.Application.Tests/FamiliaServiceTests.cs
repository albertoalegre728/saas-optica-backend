using Optica.Application.Common.Exceptions;
using Optica.Application.Familias;
using Optica.Application.Familias.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class FamiliaServiceTests
{
    private readonly FamiliaRepositorioFake _familias = new();
    private readonly FamiliaService _servicio;

    public FamiliaServiceTests()
    {
        _servicio = new FamiliaService(_familias);
    }

    private static CrearFamiliaDto Solicitud(string nombre = "Monturas")
    {
        return new CrearFamiliaDto(nombre, "Armazones ópticos");
    }

    [Fact]
    public async Task Crear_ConNombreValido_RegistraActiva()
    {
        var dto = await _servicio.CrearAsync(Solicitud("  Monturas  "));

        Assert.True(dto.Id > 0);
        Assert.Equal("Monturas", dto.Nombre);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoCaseInsensitive_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Monturas"));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("  monturas  ")));
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoDeUnaFamiliaInactiva_LanzaConflictoException()
    {
        var existente = await _servicio.CrearAsync(Solicitud("Monturas"));
        await _servicio.DesactivarAsync(existente.Id);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("MONTURAS")));
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(Solicitud("   ")));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        _familias.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud()));
    }

    [Fact]
    public async Task Listar_SinFiltro_DevuelveTodasYFiltraPorEstado()
    {
        var activa = await _servicio.CrearAsync(Solicitud("Monturas"));
        var inactiva = await _servicio.CrearAsync(Solicitud("Lentes"));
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
        Assert.Equal("Monturas", dto.Nombre);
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

        var editada = await _servicio.EditarAsync(creada.Id, new ActualizarFamiliaDto("Lentes", null));

        Assert.Equal("Lentes", editada.Nombre);
        Assert.Null(editada.Descripcion);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtraFamilia_LanzaConflictoException()
    {
        await _servicio.CrearAsync(Solicitud("Monturas"));
        var segunda = await _servicio.CrearAsync(Solicitud("Lentes"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segunda.Id, new ActualizarFamiliaDto("monturas", null)));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var creada = await _servicio.CrearAsync(Solicitud("Monturas"));

        var editada = await _servicio.EditarAsync(creada.Id, new ActualizarFamiliaDto("Monturas", "Otra"));

        Assert.Equal("Monturas", editada.Nombre);
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new ActualizarFamiliaDto("Lentes", null)));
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
