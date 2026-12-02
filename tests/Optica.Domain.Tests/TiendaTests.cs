using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class TiendaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Tienda CrearValida()
    {
        return Tienda.Crear(1, "Piura Centro", "Av. Grau 123", "073300000", "999888777", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivaYNormaliza()
    {
        var tienda = Tienda.Crear(
            1, "  Piura Centro  ", "  Av. Grau 123  ", "  073300000  ", "  999888777  ", Fecha);

        Assert.Equal("Piura Centro", tienda.Nombre);
        Assert.Equal("Av. Grau 123", tienda.Direccion);
        Assert.Equal("073300000", tienda.Telefono);
        Assert.Equal("999888777", tienda.Celular);
        Assert.True(tienda.Activo);
        Assert.Equal(Fecha, tienda.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacionDelNombre()
    {
        var tienda = Tienda.Crear(1, "  pIuRa oPeN pLaZa  ", "Dirección", null, null, Fecha);

        Assert.Equal("pIuRa oPeN pLaZa", tienda.Nombre);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => Tienda.Crear(1, nombre!, "Dirección", null, null, Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConDireccionVacia_LanzaReglaDeDominioException(string? direccion)
    {
        Assert.Throws<ReglaDeDominioException>(() => Tienda.Crear(1, "Piura Centro", direccion!, null, null, Fecha));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConOpcionalesVacios_LosDejaNulos(string? valor)
    {
        var tienda = Tienda.Crear(1, "Piura Centro", "Av. Grau 123", valor, valor, Fecha);

        Assert.Null(tienda.Telefono);
        Assert.Null(tienda.Celular);
    }

    [Fact]
    public void Editar_ActualizaDatosYNoCambiaIdOrganizacionActivoFechaCreacion()
    {
        var tienda = CrearValida();
        tienda.Desactivar();

        tienda.Editar("Piura Open Plaza", "Nueva Dirección", "111", null);

        Assert.Equal("Piura Open Plaza", tienda.Nombre);
        Assert.Equal("Nueva Dirección", tienda.Direccion);
        Assert.Equal("111", tienda.Telefono);
        Assert.Null(tienda.Celular);
        Assert.Equal(1, tienda.OrganizacionId);
        Assert.False(tienda.Activo);
        Assert.Equal(Fecha, tienda.FechaCreacion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var tienda = CrearValida();

        Assert.Throws<ReglaDeDominioException>(() => tienda.Editar("  ", "Dirección", null, null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var tienda = CrearValida();

        tienda.Desactivar();
        Assert.False(tienda.Activo);

        tienda.Activar();
        Assert.True(tienda.Activo);
    }
}
