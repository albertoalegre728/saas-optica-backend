using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class CorrelativoVentaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_GuardaElNumeroAnteriorAlInicial()
    {
        var correlativo = CorrelativoVenta.Crear(1, "  V001  ", 100, Fecha);

        Assert.Equal(1, correlativo.TiendaId);
        Assert.Equal("V001", correlativo.Serie);
        Assert.Equal(99, correlativo.UltimoNumero);
        Assert.True(correlativo.Activo);
        Assert.Equal(Fecha, correlativo.FechaCreacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConSerieVacia_LanzaReglaDeDominioException(string? serie)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => CorrelativoVenta.Crear(1, serie!, 1, Fecha));
    }

    [Fact]
    public void Crear_ConSerieDemasiadoLarga_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => CorrelativoVenta.Crear(1, new string('V', 21), 1, Fecha));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConNumeroInicialInvalido_LanzaReglaDeDominioException(long numero)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => CorrelativoVenta.Crear(1, "V001", numero, Fecha));
    }

    [Fact]
    public void Crear_ConTiendaInvalida_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => CorrelativoVenta.Crear(0, "V001", 1, Fecha));
    }

    [Fact]
    public void EditarSerie_ConservaUltimoNumeroEstadoYFecha()
    {
        var correlativo = CorrelativoVenta.Crear(1, "V001", 100, Fecha);
        correlativo.Desactivar();

        correlativo.EditarSerie("  V002  ");

        Assert.Equal("V002", correlativo.Serie);
        Assert.Equal(99, correlativo.UltimoNumero);
        Assert.False(correlativo.Activo);
        Assert.Equal(Fecha, correlativo.FechaCreacion);
    }

    [Fact]
    public void DesactivarYActivar_CambianEstadoSinCambiarNumero()
    {
        var correlativo = CorrelativoVenta.Crear(1, "V001", 100, Fecha);

        correlativo.Desactivar();
        Assert.False(correlativo.Activo);
        Assert.Equal(99, correlativo.UltimoNumero);

        correlativo.Activar();
        Assert.True(correlativo.Activo);
        Assert.Equal(99, correlativo.UltimoNumero);
    }
}
