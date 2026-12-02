using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class UbicacionInventarioTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_NormalizaMayusculasYActiva()
    {
        var ubicacion = UbicacionInventario.Crear(7, "  Vitrina Principal  ", Fecha);

        Assert.Equal("VITRINA PRINCIPAL", ubicacion.Nombre);
        Assert.Equal(7, ubicacion.TiendaId);
        Assert.True(ubicacion.Activo);
        Assert.Equal(Fecha, ubicacion.FechaCreacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => UbicacionInventario.Crear(1, nombre!, Fecha));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConTiendaInvalida_LanzaReglaDeDominioException(int tiendaId)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => UbicacionInventario.Crear(tiendaId, "ESTANTE 01", Fecha));
    }

    [Fact]
    public void Editar_NormalizaYConservaTiendaEstadoYFecha()
    {
        var ubicacion = UbicacionInventario.Crear(7, "ESTANTE 01", Fecha);
        ubicacion.Desactivar();

        ubicacion.Editar("  modulo de lunas  ");

        Assert.Equal("MODULO DE LUNAS", ubicacion.Nombre);
        Assert.Equal(7, ubicacion.TiendaId);
        Assert.False(ubicacion.Activo);
        Assert.Equal(Fecha, ubicacion.FechaCreacion);
    }

    [Fact]
    public void DesactivarYActivar_CambianEstadoSinCambiarFecha()
    {
        var ubicacion = UbicacionInventario.Crear(7, "ALMACEN", Fecha);

        ubicacion.Desactivar();
        Assert.False(ubicacion.Activo);

        ubicacion.Activar();
        Assert.True(ubicacion.Activo);
        Assert.Equal(Fecha, ubicacion.FechaCreacion);
    }
}
