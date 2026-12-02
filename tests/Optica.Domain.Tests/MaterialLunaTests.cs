using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class MaterialLunaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static MaterialLuna CrearValido(string nombre = "Policarbonato")
    {
        return MaterialLuna.Crear(nombre, "Material liviano", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var material = MaterialLuna.Crear("  Policarbonato  ", "  Material liviano  ", Fecha);

        Assert.Equal("Policarbonato", material.Nombre);
        Assert.Equal("Material liviano", material.Descripcion);
        Assert.True(material.Activo);
        Assert.Equal(Fecha, material.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacionYLosAcentos()
    {
        var material = MaterialLuna.Crear("  CR-39  ", "  Índice alto  ", Fecha);

        Assert.Equal("CR-39", material.Nombre);
        Assert.Equal("Índice alto", material.Descripcion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => MaterialLuna.Crear(nombre!, null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => MaterialLuna.Crear(new string('A', 46), null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreEnElLimite_EsValido()
    {
        var nombre = new string('A', 45);

        Assert.Equal(nombre, MaterialLuna.Crear(nombre, null, Fecha).Nombre);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConDescripcionVacia_LaDejaNula(string? descripcion)
    {
        Assert.Null(MaterialLuna.Crear("Policarbonato", descripcion, Fecha).Descripcion);
    }

    [Fact]
    public void Crear_ConDescripcionDemasiadoLarga_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => MaterialLuna.Crear("Policarbonato", new string('A', 46), Fecha));
    }

    [Fact]
    public void Editar_ActualizaDatosSinCambiarEstadoNiFecha()
    {
        var material = CrearValido();
        material.Desactivar();

        material.Editar("  Mineral  ", null);

        Assert.Equal("Mineral", material.Nombre);
        Assert.Null(material.Descripcion);
        Assert.False(material.Activo);
        Assert.Equal(Fecha, material.FechaCreacion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var material = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => material.Editar("   ", null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoSinCambiarFecha()
    {
        var material = CrearValido();

        material.Desactivar();
        Assert.False(material.Activo);

        material.Activar();
        Assert.True(material.Activo);
        Assert.Equal(Fecha, material.FechaCreacion);
    }
}
