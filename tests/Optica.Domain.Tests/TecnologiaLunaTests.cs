using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class TecnologiaLunaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static TecnologiaLuna CrearValida(string nombre = "Antirreflejo")
    {
        return TecnologiaLuna.Crear(nombre, "Recubrimiento antirreflejo", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivaYNormaliza()
    {
        var tecnologia = TecnologiaLuna.Crear("  Antirreflejo  ", "  Recubrimiento antirreflejo  ", Fecha);

        Assert.Equal("Antirreflejo", tecnologia.Nombre);
        Assert.Equal("Recubrimiento antirreflejo", tecnologia.Descripcion);
        Assert.True(tecnologia.Activo);
        Assert.Equal(Fecha, tecnologia.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacionYLosAcentos()
    {
        var tecnologia = TecnologiaLuna.Crear("  Fotocromática  ", "  Óptica  ", Fecha);

        Assert.Equal("Fotocromática", tecnologia.Nombre);
        Assert.Equal("Óptica", tecnologia.Descripcion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => TecnologiaLuna.Crear(nombre!, null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => TecnologiaLuna.Crear(new string('A', 46), null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreEnElLimite_EsValido()
    {
        var nombre = new string('A', 45);

        Assert.Equal(nombre, TecnologiaLuna.Crear(nombre, null, Fecha).Nombre);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConDescripcionVacia_LaDejaNula(string? descripcion)
    {
        Assert.Null(TecnologiaLuna.Crear("Antirreflejo", descripcion, Fecha).Descripcion);
    }

    [Fact]
    public void Crear_ConDescripcionDemasiadoLarga_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => TecnologiaLuna.Crear("Antirreflejo", new string('A', 46), Fecha));
    }

    [Fact]
    public void Editar_ActualizaDatosSinCambiarEstadoNiFecha()
    {
        var tecnologia = CrearValida();
        tecnologia.Desactivar();

        tecnologia.Editar("  Blue cut  ", null);

        Assert.Equal("Blue cut", tecnologia.Nombre);
        Assert.Null(tecnologia.Descripcion);
        Assert.False(tecnologia.Activo);
        Assert.Equal(Fecha, tecnologia.FechaCreacion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var tecnologia = CrearValida();

        Assert.Throws<ReglaDeDominioException>(() => tecnologia.Editar("   ", null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoSinCambiarFecha()
    {
        var tecnologia = CrearValida();

        tecnologia.Desactivar();
        Assert.False(tecnologia.Activo);

        tecnologia.Activar();
        Assert.True(tecnologia.Activo);
        Assert.Equal(Fecha, tecnologia.FechaCreacion);
    }
}
