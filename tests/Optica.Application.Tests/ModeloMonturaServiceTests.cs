using Optica.Application.Common.Exceptions;
using Optica.Application.MarcasMontura;
using Optica.Application.ModelosMontura;
using Optica.Application.ModelosMontura.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class ModeloMonturaServiceTests
{
    private readonly ModeloMonturaRepositorioFake _modelos = new();
    private readonly MarcaMonturaRepositorioFake _marcas = new();
    private readonly ModeloMonturaService _servicio;

    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    public ModeloMonturaServiceTests()
    {
        _servicio = new ModeloMonturaService(_modelos, _marcas);
    }

    private int SembrarMarcaActiva(string nombre = "Ray-Ban")
    {
        var marca = MarcaMontura.Crear(nombre, Fecha);
        _marcas.Sembrar(marca);
        return marca.Id;
    }

    private static CrearModeloMonturaDto Solicitud(string nombre, int marcaId)
    {
        return new CrearModeloMonturaDto(nombre, marcaId);
    }

    [Fact]
    public async Task Crear_ConMarcaActivaExistente_RegistraActivo()
    {
        var marcaId = SembrarMarcaActiva();

        var dto = await _servicio.CrearAsync(Solicitud("  Aviador  ", marcaId));

        Assert.True(dto.Id > 0);
        Assert.Equal("Aviador", dto.Nombre);
        Assert.Equal(marcaId, dto.MarcaId);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConMarcaInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(Solicitud("Aviador", 999)));
    }

    [Fact]
    public async Task Crear_ConMarcaInactiva_LanzaConflictoException()
    {
        var marcaId = SembrarMarcaActiva();
        _marcas.Todos.First(m => m.Id == marcaId).Desactivar();

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("Aviador", marcaId)));
    }

    [Fact]
    public async Task Crear_ConNombreDuplicadoEnLaMismaMarca_LanzaConflictoException()
    {
        var marcaId = SembrarMarcaActiva();
        await _servicio.CrearAsync(Solicitud("Aviador", marcaId));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("  aviador  ", marcaId)));
    }

    [Fact]
    public async Task Crear_PermiteElMismoNombreEnMarcasDistintas()
    {
        var marcaA = SembrarMarcaActiva("Ray-Ban");
        var marcaB = SembrarMarcaActiva("Oakley");

        var modeloA = await _servicio.CrearAsync(Solicitud("Aviador", marcaA));
        var modeloB = await _servicio.CrearAsync(Solicitud("Aviador", marcaB));

        Assert.Equal("Aviador", modeloA.Nombre);
        Assert.Equal("Aviador", modeloB.Nombre);
    }

    [Fact]
    public async Task Crear_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var marcaId = SembrarMarcaActiva();

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(Solicitud("   ", marcaId)));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var marcaId = SembrarMarcaActiva();
        _modelos.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(Solicitud("Aviador", marcaId)));
    }

    [Fact]
    public async Task Listar_FiltraPorEstadoYPorMarca()
    {
        var marcaA = SembrarMarcaActiva("Ray-Ban");
        var marcaB = SembrarMarcaActiva("Oakley");
        var activo = await _servicio.CrearAsync(Solicitud("Aviador", marcaA));
        var inactivo = await _servicio.CrearAsync(Solicitud("Wayfarer", marcaA));
        await _servicio.CrearAsync(Solicitud("Holbrook", marcaB));
        await _servicio.DesactivarAsync(inactivo.Id);

        Assert.Equal(3, (await _servicio.ListarAsync(null, null)).Count);
        Assert.Single(await _servicio.ListarAsync(true, marcaA));
        var inactivos = await _servicio.ListarAsync(false, marcaA);
        Assert.Single(inactivos);
        Assert.Equal(inactivo.Id, inactivos[0].Id);
        Assert.Equal(2, (await _servicio.ListarAsync(null, marcaA)).Count);
        Assert.Single(await _servicio.ListarAsync(null, marcaB));
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var marcaId = SembrarMarcaActiva();
        var creado = await _servicio.CrearAsync(Solicitud("Aviador", marcaId));

        var dto = await _servicio.ObtenerAsync(creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal("Aviador", dto.Nombre);
        Assert.Equal(marcaId, dto.MarcaId);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Editar_CambiaNombreYMarcaSinCambiarEstadoNiFecha()
    {
        var marcaA = SembrarMarcaActiva("Ray-Ban");
        var marcaB = SembrarMarcaActiva("Oakley");
        var creado = await _servicio.CrearAsync(Solicitud("Aviador", marcaA));
        await _servicio.DesactivarAsync(creado.Id);

        var editado = await _servicio.EditarAsync(creado.Id, new ActualizarModeloMonturaDto("Holbrook", marcaB));

        Assert.Equal("Holbrook", editado.Nombre);
        Assert.Equal(marcaB, editado.MarcaId);
        Assert.False(editado.Activo);
        Assert.Equal(creado.FechaCreacion, editado.FechaCreacion);
    }

    [Fact]
    public async Task Editar_ConNombreDuplicadoEnLaMarcaDestino_LanzaConflictoException()
    {
        var marcaA = SembrarMarcaActiva("Ray-Ban");
        var marcaB = SembrarMarcaActiva("Oakley");
        await _servicio.CrearAsync(Solicitud("Aviador", marcaA));
        var modeloB = await _servicio.CrearAsync(Solicitud("Holbrook", marcaB));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(modeloB.Id, new ActualizarModeloMonturaDto("aviador", marcaA)));
    }

    [Fact]
    public async Task Editar_ConMarcaDestinoInactiva_LanzaConflictoException()
    {
        var marcaA = SembrarMarcaActiva("Ray-Ban");
        var marcaB = SembrarMarcaActiva("Oakley");
        _marcas.Todos.First(m => m.Id == marcaB).Desactivar();
        var modelo = await _servicio.CrearAsync(Solicitud("Aviador", marcaA));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.EditarAsync(modelo.Id, new ActualizarModeloMonturaDto("Aviador", marcaB)));
    }

    [Fact]
    public async Task Editar_ConMarcaDestinoInexistente_LanzaNoEncontradoException()
    {
        var marcaA = SembrarMarcaActiva("Ray-Ban");
        var modelo = await _servicio.CrearAsync(Solicitud("Aviador", marcaA));

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(modelo.Id, new ActualizarModeloMonturaDto("Aviador", 999)));
    }

    [Fact]
    public async Task Editar_Inexistente_LanzaNoEncontradoException()
    {
        var marcaId = SembrarMarcaActiva();

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.EditarAsync(999, new ActualizarModeloMonturaDto("Aviador", marcaId)));
    }

    [Fact]
    public async Task DesactivarYReactivar_ConMarcaActiva_SonIdempotentesYSinCambiarFecha()
    {
        var marcaId = SembrarMarcaActiva();
        var creado = await _servicio.CrearAsync(Solicitud("Aviador", marcaId));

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
    public async Task Reactivar_ConMarcaInactiva_LanzaConflictoException()
    {
        var marcaId = SembrarMarcaActiva();
        var creado = await _servicio.CrearAsync(Solicitud("Aviador", marcaId));
        await _servicio.DesactivarAsync(creado.Id);
        _marcas.Todos.First(m => m.Id == marcaId).Desactivar();

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.ReactivarAsync(creado.Id));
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
