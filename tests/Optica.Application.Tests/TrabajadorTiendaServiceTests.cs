using Optica.Application.Common.Exceptions;
using Optica.Application.TrabajadorTiendas;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class TrabajadorTiendaServiceTests
{
    private readonly TrabajadorTiendaRepositorioFake _asignaciones = new();
    private readonly TrabajadorRepositorioFake _trabajadores = new();
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly TrabajadorTiendaService _servicio;

    private int _contador;

    public TrabajadorTiendaServiceTests()
    {
        _servicio = new TrabajadorTiendaService(_asignaciones, _trabajadores, _tiendas);
    }

    private Trabajador SembrarTrabajador(int organizacionId, bool activo = true)
    {
        _contador++;
        var trabajador = Trabajador.Crear(
            organizacionId, TipoDocumentoTrabajador.DNI, _contador.ToString("D8"), "Juan", "Pérez", "Gómez",
            null, null, null, null, null, "Vendedor", null, new DateOnly(2024, 1, 15), DateTimeOffset.UtcNow);

        if (!activo)
        {
            trabajador.Desactivar(new DateOnly(2026, 1, 1));
        }

        _trabajadores.Sembrar(trabajador);
        return trabajador;
    }

    private Tienda SembrarTienda(int organizacionId, bool activo = true)
    {
        _contador++;
        var tienda = Tienda.Crear(organizacionId, $"Tienda {_contador}", "Dirección", null, null, DateTimeOffset.UtcNow);

        if (!activo)
        {
            tienda.Desactivar();
        }

        _tiendas.Sembrar(tienda);
        return tienda;
    }

    [Fact]
    public async Task Asignar_ConTrabajadorYTiendaValidos_CreaLaAsignacion()
    {
        var trabajador = SembrarTrabajador(1);
        var tienda = SembrarTienda(1);

        var dto = await _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 1, 15));

        Assert.True(dto.Id > 0);
        Assert.Equal(trabajador.Id, dto.TrabajadorId);
        Assert.Equal(tienda.Id, dto.TiendaId);
        Assert.True(dto.Activo);
        Assert.Null(dto.FechaFin);
    }

    [Fact]
    public async Task Asignar_ConTrabajadorInexistente_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda(1);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.AsignarAsync(1, 999, tienda.Id, new DateOnly(2026, 1, 15)));
    }

    [Fact]
    public async Task Asignar_ConTiendaInexistente_LanzaNoEncontradoException()
    {
        var trabajador = SembrarTrabajador(1);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.AsignarAsync(1, trabajador.Id, 999, new DateOnly(2026, 1, 15)));
    }

    [Fact]
    public async Task Asignar_TiendaDeOtraOrganizacion_LanzaNoEncontradoException()
    {
        var trabajador = SembrarTrabajador(1);
        var tienda = SembrarTienda(2);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 1, 15)));
    }

    [Fact]
    public async Task Asignar_ConTrabajadorInactivo_LanzaReglaDeDominioException()
    {
        var trabajador = SembrarTrabajador(1, activo: false);
        var tienda = SembrarTienda(1);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 1, 15)));
    }

    [Fact]
    public async Task Asignar_ConTiendaInactiva_LanzaReglaDeDominioException()
    {
        var trabajador = SembrarTrabajador(1);
        var tienda = SembrarTienda(1, activo: false);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 1, 15)));
    }

    [Fact]
    public async Task Asignar_DuplicadaActiva_LanzaConflictoException()
    {
        var trabajador = SembrarTrabajador(1);
        var tienda = SembrarTienda(1);
        await _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 1, 15));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 2, 1)));
    }

    [Fact]
    public async Task Asignar_SinFechaInicio_UsaLaFechaActual()
    {
        var trabajador = SembrarTrabajador(1);
        var tienda = SembrarTienda(1);

        var dto = await _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, null);

        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), dto.FechaInicio);
    }

    [Fact]
    public async Task ListarTiendasDeTrabajador_PorDefectoDevuelveVigentes()
    {
        var trabajador = SembrarTrabajador(1);
        var tiendaA = SembrarTienda(1);
        var tiendaB = SembrarTienda(1);
        var vigente = await _servicio.AsignarAsync(1, trabajador.Id, tiendaA.Id, new DateOnly(2026, 1, 1));
        var historica = await _servicio.AsignarAsync(1, trabajador.Id, tiendaB.Id, new DateOnly(2025, 1, 1));
        await _servicio.FinalizarAsync(1, historica.Id, new DateOnly(2026, 6, 30));

        var vigentes = await _servicio.ListarTiendasDeTrabajadorAsync(1, trabajador.Id, incluirHistoricos: false);
        var todos = await _servicio.ListarTiendasDeTrabajadorAsync(1, trabajador.Id, incluirHistoricos: true);

        Assert.Single(vigentes);
        Assert.Equal(vigente.Id, vigentes[0].Id);
        Assert.Equal(2, todos.Count);
    }

    [Fact]
    public async Task ListarTrabajadoresDeTienda_PorDefectoDevuelveVigentes()
    {
        var trabajadorA = SembrarTrabajador(1);
        var trabajadorB = SembrarTrabajador(1);
        var tienda = SembrarTienda(1);
        var vigente = await _servicio.AsignarAsync(1, trabajadorA.Id, tienda.Id, new DateOnly(2026, 1, 1));
        var historica = await _servicio.AsignarAsync(1, trabajadorB.Id, tienda.Id, new DateOnly(2025, 1, 1));
        await _servicio.FinalizarAsync(1, historica.Id, new DateOnly(2026, 6, 30));

        var vigentes = await _servicio.ListarTrabajadoresDeTiendaAsync(1, tienda.Id, incluirHistoricos: false);
        var todos = await _servicio.ListarTrabajadoresDeTiendaAsync(1, tienda.Id, incluirHistoricos: true);

        Assert.Single(vigentes);
        Assert.Equal(vigente.Id, vigentes[0].Id);
        Assert.Equal(2, todos.Count);
    }

    [Fact]
    public async Task Finalizar_SinFecha_UsaLaFechaActualYNoEliminaElRegistro()
    {
        var trabajador = SembrarTrabajador(1);
        var tienda = SembrarTienda(1);
        var asignacion = await _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 1, 1));

        await _servicio.FinalizarAsync(1, asignacion.Id, null);

        var historial = await _servicio.ListarTiendasDeTrabajadorAsync(1, trabajador.Id, incluirHistoricos: true);
        Assert.Single(historial);
        Assert.False(historial[0].Activo);
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow), historial[0].FechaFin);
    }

    [Fact]
    public async Task Reactivar_LimpiaFechaFin()
    {
        var trabajador = SembrarTrabajador(1);
        var tienda = SembrarTienda(1);
        var asignacion = await _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 1, 1));
        await _servicio.FinalizarAsync(1, asignacion.Id, new DateOnly(2026, 6, 30));

        await _servicio.ReactivarAsync(1, asignacion.Id);

        var dto = await _servicio.ListarTiendasDeTrabajadorAsync(1, trabajador.Id, incluirHistoricos: false);
        Assert.Single(dto);
        Assert.True(dto[0].Activo);
        Assert.Null(dto[0].FechaFin);
    }

    [Fact]
    public async Task Reactivar_CuandoExisteOtraActiva_LanzaConflictoException()
    {
        var trabajador = SembrarTrabajador(1);
        var tienda = SembrarTienda(1);
        var primera = await _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2025, 1, 1));
        await _servicio.FinalizarAsync(1, primera.Id, new DateOnly(2026, 6, 30));
        await _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 7, 1));

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.ReactivarAsync(1, primera.Id));
    }

    [Fact]
    public async Task Reactivar_ConTrabajadorInactivo_LanzaReglaDeDominioException()
    {
        var trabajador = SembrarTrabajador(1);
        var tienda = SembrarTienda(1);
        var asignacion = await _servicio.AsignarAsync(1, trabajador.Id, tienda.Id, new DateOnly(2026, 1, 1));
        await _servicio.FinalizarAsync(1, asignacion.Id, new DateOnly(2026, 6, 30));
        trabajador.Desactivar(new DateOnly(2026, 7, 1));

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.ReactivarAsync(1, asignacion.Id));
    }

    [Fact]
    public async Task Finalizar_AsignacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.FinalizarAsync(1, 999, null));
    }

    [Fact]
    public async Task Reactivar_AsignacionInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ReactivarAsync(1, 999));
    }
}
