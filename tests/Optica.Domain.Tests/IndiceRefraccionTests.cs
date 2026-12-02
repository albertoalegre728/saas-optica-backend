using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class IndiceRefraccionTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static IndiceRefraccion CrearValido(string nombre = "1.50")
    {
        return IndiceRefraccion.Crear(nombre, "Índice estándar", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var indice = IndiceRefraccion.Crear("  1.50  ", "  Índice estándar  ", Fecha);

        Assert.Equal("1.50", indice.Nombre);
        Assert.Equal("Índice estándar", indice.Descripcion);
        Assert.True(indice.Activo);
        Assert.Equal(Fecha, indice.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacionYLosAcentos()
    {
        var indice = IndiceRefraccion.Crear("  Índice Uno  ", "  Descripción  ", Fecha);

        Assert.Equal("Índice Uno", indice.Nombre);
        Assert.Equal("Descripción", indice.Descripcion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => IndiceRefraccion.Crear(nombre!, null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => IndiceRefraccion.Crear(new string('A', 46), null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreEnElLimite_EsValido()
    {
        var nombre = new string('A', 45);

        Assert.Equal(nombre, IndiceRefraccion.Crear(nombre, null, Fecha).Nombre);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConDescripcionVacia_LaDejaNula(string? descripcion)
    {
        Assert.Null(IndiceRefraccion.Crear("1.50", descripcion, Fecha).Descripcion);
    }

    [Fact]
    public void Crear_ConDescripcionDemasiadoLarga_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => IndiceRefraccion.Crear("1.50", new string('A', 46), Fecha));
    }

    [Fact]
    public void Editar_ActualizaDatosSinCambiarEstadoNiFecha()
    {
        var indice = CrearValido();
        indice.Desactivar();

        indice.Editar("  1.67  ", null);

        Assert.Equal("1.67", indice.Nombre);
        Assert.Null(indice.Descripcion);
        Assert.False(indice.Activo);
        Assert.Equal(Fecha, indice.FechaCreacion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var indice = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => indice.Editar("   ", null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoSinCambiarFecha()
    {
        var indice = CrearValido();

        indice.Desactivar();
        Assert.False(indice.Activo);

        indice.Activar();
        Assert.True(indice.Activo);
        Assert.Equal(Fecha, indice.FechaCreacion);
    }
}
