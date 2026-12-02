using Optica.Application.Authentication;
using Optica.Application.Common.Exceptions;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

public class TiendaSeleccionServiceTests
{
    private readonly UsuarioTiendaRepositorioFake _asignaciones = new();
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly TiendaSeleccionService _servicio;

    private int _contadorTienda;

    public TiendaSeleccionServiceTests()
    {
        _servicio = new TiendaSeleccionService(_asignaciones, _tiendas);
    }

    private Tienda SembrarTienda(int organizacionId, bool activo = true)
    {
        _contadorTienda++;
        var tienda = Tienda.Crear(
            organizacionId,
            $"Tienda {_contadorTienda}",
            "Dirección",
            null,
            null,
            DateTimeOffset.UtcNow);

        if (!activo)
        {
            tienda.Desactivar();
        }

        _tiendas.Sembrar(tienda);
        return tienda;
    }

    private void SembrarAsignacion(int organizacionId, int usuarioId, int tiendaId)
    {
        _asignaciones.Sembrar(UsuarioTienda.Crear(
            organizacionId, usuarioId, tiendaId, DateTimeOffset.UtcNow));
    }

    [Fact]
    public async Task ObtenerPorDefecto_ConUnaTiendaActiva_DevuelveEsaTienda()
    {
        var tienda = SembrarTienda(1);
        SembrarAsignacion(1, 10, tienda.Id);

        var resultado = await _servicio.ObtenerTiendaPorDefectoAsync(1, 10);

        Assert.Equal(tienda.Id, resultado.Id);
    }

    [Fact]
    public async Task ObtenerPorDefecto_ConVariasTiendas_DevuelveLaDeMenorId()
    {
        var primera = SembrarTienda(1);
        var segunda = SembrarTienda(1);
        SembrarAsignacion(1, 10, segunda.Id);
        SembrarAsignacion(1, 10, primera.Id);

        var resultado = await _servicio.ObtenerTiendaPorDefectoAsync(1, 10);

        Assert.Equal(primera.Id, resultado.Id);
    }

    [Fact]
    public async Task ObtenerPorDefecto_IgnoraTiendasInactivas()
    {
        var inactiva = SembrarTienda(1, activo: false);
        var activa = SembrarTienda(1);
        SembrarAsignacion(1, 10, inactiva.Id);
        SembrarAsignacion(1, 10, activa.Id);

        var resultado = await _servicio.ObtenerTiendaPorDefectoAsync(1, 10);

        Assert.Equal(activa.Id, resultado.Id);
    }

    [Fact]
    public async Task ObtenerPorDefecto_SinTiendasActivas_LanzaSinTiendaAsignadaException()
    {
        var inactiva = SembrarTienda(1, activo: false);
        SembrarAsignacion(1, 10, inactiva.Id);

        await Assert.ThrowsAsync<SinTiendaAsignadaException>(
            () => _servicio.ObtenerTiendaPorDefectoAsync(1, 10));
    }

    [Fact]
    public async Task ObtenerPorDefecto_SinAsignaciones_LanzaSinTiendaAsignadaException()
    {
        SembrarTienda(1);

        await Assert.ThrowsAsync<SinTiendaAsignadaException>(
            () => _servicio.ObtenerTiendaPorDefectoAsync(1, 10));
    }

    [Fact]
    public async Task ListarDisponibles_DevuelveSoloTiendasActivasAsignadasYOrdenadas()
    {
        var primera = SembrarTienda(1);
        var segunda = SembrarTienda(1);
        var inactiva = SembrarTienda(1, activo: false);
        SembrarAsignacion(1, 10, segunda.Id);
        SembrarAsignacion(1, 10, inactiva.Id);
        SembrarAsignacion(1, 10, primera.Id);

        var resultado = await _servicio.ListarDisponiblesAsync(1, 10);

        Assert.Equal(new[] { primera.Id, segunda.Id }, resultado.Select(t => t.Id));
    }

    [Fact]
    public async Task EstaAsignada_ConTiendaActivaAsignada_DevuelveTrue()
    {
        var tienda = SembrarTienda(1);
        SembrarAsignacion(1, 10, tienda.Id);

        Assert.True(await _servicio.EstaAsignadaAsync(1, 10, tienda.Id));
    }

    [Fact]
    public async Task EstaAsignada_ConTiendaNoAsignada_DevuelveFalse()
    {
        var tienda = SembrarTienda(1);

        Assert.False(await _servicio.EstaAsignadaAsync(1, 10, tienda.Id));
    }

    [Fact]
    public async Task EstaAsignada_ConTiendaInactiva_DevuelveFalse()
    {
        var tienda = SembrarTienda(1, activo: false);
        SembrarAsignacion(1, 10, tienda.Id);

        Assert.False(await _servicio.EstaAsignadaAsync(1, 10, tienda.Id));
    }

    [Fact]
    public async Task EstaAsignada_ConTiendaDeOtraOrganizacion_DevuelveFalse()
    {
        var tienda = SembrarTienda(2);
        SembrarAsignacion(1, 10, tienda.Id);

        Assert.False(await _servicio.EstaAsignadaAsync(1, 10, tienda.Id));
    }
}
