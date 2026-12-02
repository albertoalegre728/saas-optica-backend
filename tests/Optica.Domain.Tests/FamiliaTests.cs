using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class FamiliaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Familia CrearValida(string nombre = "Monturas")
    {
        return Familia.Crear(nombre, "Armazones ópticos", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivaYNormaliza()
    {
        var familia = Familia.Crear("  Monturas  ", "  Armazones ópticos  ", Fecha);

        Assert.Equal("Monturas", familia.Nombre);
        Assert.Equal("Armazones ópticos", familia.Descripcion);
        Assert.True(familia.Activo);
        Assert.Equal(Fecha, familia.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacionDelNombre()
    {
        var familia = Familia.Crear("  MoNtUrAs  ", null, Fecha);

        Assert.Equal("MoNtUrAs", familia.Nombre);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => Familia.Crear(nombre!, null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        var nombre = new string('A', Familia.LongitudMaximaNombre + 1);

        Assert.Throws<ReglaDeDominioException>(() => Familia.Crear(nombre, null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreEnElLimite_EsValido()
    {
        var nombre = new string('A', Familia.LongitudMaximaNombre);

        var familia = Familia.Crear(nombre, null, Fecha);

        Assert.Equal(nombre, familia.Nombre);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConDescripcionVacia_LaDejaNula(string? descripcion)
    {
        var familia = Familia.Crear("Monturas", descripcion, Fecha);

        Assert.Null(familia.Descripcion);
    }

    [Fact]
    public void Editar_ActualizaDatosYNoCambiaCamposControlados()
    {
        var familia = CrearValida();
        familia.Desactivar();

        familia.Editar("  Lentes  ", "  Lunas y lentes de contacto  ");

        Assert.Equal("Lentes", familia.Nombre);
        Assert.Equal("Lunas y lentes de contacto", familia.Descripcion);
        Assert.False(familia.Activo);
        Assert.Equal(Fecha, familia.FechaCreacion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var familia = CrearValida();

        Assert.Throws<ReglaDeDominioException>(() => familia.Editar("  ", null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var familia = CrearValida();

        familia.Desactivar();
        Assert.False(familia.Activo);

        familia.Activar();
        Assert.True(familia.Activo);
    }
}
