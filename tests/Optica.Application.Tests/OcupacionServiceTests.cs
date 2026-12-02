using Optica.Application.Common.Exceptions;
using Optica.Application.Ocupaciones;
using Optica.Application.Ocupaciones.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class OcupacionServiceTests
{
    private readonly OcupacionRepositorioFake _repositorio = new();
    private readonly OcupacionService _servicio;

    public OcupacionServiceTests()
    {
        _servicio = new OcupacionService(_repositorio);
    }

    [Fact]
    public async Task Crear_ConNombreValido_RegistraLaOcupacionComoActiva()
    {
        var ocupacion = await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));

        Assert.True(ocupacion.Id > 0);
        Assert.Equal("Abogado", ocupacion.Nombre);
        Assert.True(ocupacion.Activo);
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.CrearAsync(new CrearOcupacionDto("   ")));
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoActivo_LanzaConflictoException()
    {
        await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(new CrearOcupacionDto("ABOGADO")));
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoInactivo_LanzaConflictoException()
    {
        var existente = await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));
        await _servicio.DesactivarAsync(existente.Id);

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.CrearAsync(new CrearOcupacionDto("abogado")));
    }

    [Fact]
    public async Task Listar_SinFiltro_DevuelveTodasLasOcupaciones()
    {
        await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));
        var segunda = await _servicio.CrearAsync(new CrearOcupacionDto("Médico"));
        await _servicio.DesactivarAsync(segunda.Id);

        var resultado = await _servicio.ListarAsync(activo: null);

        Assert.Equal(2, resultado.Count);
    }

    [Fact]
    public async Task Listar_SoloActivas_ExcluyeLasInactivas()
    {
        await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));
        var segunda = await _servicio.CrearAsync(new CrearOcupacionDto("Médico"));
        await _servicio.DesactivarAsync(segunda.Id);

        var resultado = await _servicio.ListarAsync(activo: true);

        Assert.Single(resultado);
        Assert.Equal("Abogado", resultado[0].Nombre);
    }

    [Fact]
    public async Task Editar_ConNombreValido_ActualizaElNombre()
    {
        var creada = await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));

        var editada = await _servicio.EditarAsync(creada.Id, new EditarOcupacionDto("Médico"));

        Assert.Equal("Médico", editada.Nombre);
    }

    [Fact]
    public async Task Editar_AUnNombreDeOtraOcupacion_LanzaConflictoException()
    {
        await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));
        var segunda = await _servicio.CrearAsync(new CrearOcupacionDto("Médico"));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(segunda.Id, new EditarOcupacionDto("abogado")));
    }

    [Fact]
    public async Task Editar_ConElMismoNombre_NoGeneraConflicto()
    {
        var creada = await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));

        var editada = await _servicio.EditarAsync(creada.Id, new EditarOcupacionDto("Abogado"));

        Assert.Equal("Abogado", editada.Nombre);
    }

    [Fact]
    public async Task Editar_ConIdInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(99, new EditarOcupacionDto("Abogado")));
    }

    [Fact]
    public async Task Desactivar_MarcaLaOcupacionComoInactiva()
    {
        var creada = await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));

        await _servicio.DesactivarAsync(creada.Id);

        var inactivas = await _servicio.ListarAsync(activo: false);
        Assert.Contains(inactivas, o => o.Id == creada.Id);
    }

    [Fact]
    public async Task Desactivar_ConIdInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.DesactivarAsync(99));
    }

    [Fact]
    public async Task Reactivar_MarcaLaOcupacionComoActiva()
    {
        var creada = await _servicio.CrearAsync(new CrearOcupacionDto("Abogado"));
        await _servicio.DesactivarAsync(creada.Id);

        await _servicio.ReactivarAsync(creada.Id);

        var activas = await _servicio.ListarAsync(activo: true);
        Assert.Contains(activas, o => o.Id == creada.Id && o.Activo);
    }

    [Fact]
    public async Task Reactivar_ConNombreDuplicadoPreexistente_LanzaConflictoException()
    {
        _repositorio.Sembrar(Ocupacion.Crear("Abogado"));

        var inactiva = Ocupacion.Crear("abogado");
        inactiva.Desactivar();
        _repositorio.Sembrar(inactiva);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.ReactivarAsync(inactiva.Id));
    }

    [Fact]
    public async Task Reactivar_ConIdInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ReactivarAsync(99));
    }
}
