using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class FocalidadLunaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static FocalidadLuna CrearValida(string nombre = "Monofocal")
    {
        return FocalidadLuna.Crear(nombre, "Focalidad única", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivaYNormaliza()
    {
        var focalidad = FocalidadLuna.Crear("  Monofocal  ", "  Focalidad única  ", Fecha);

        Assert.Equal("Monofocal", focalidad.Nombre);
        Assert.Equal("Focalidad única", focalidad.Descripcion);
        Assert.True(focalidad.Activo);
        Assert.Equal(Fecha, focalidad.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacion()
    {
        var focalidad = FocalidadLuna.Crear("  mOnOfOcAl  ", "  dEsCrIpCiÓn  ", Fecha);

        Assert.Equal("mOnOfOcAl", focalidad.Nombre);
        Assert.Equal("dEsCrIpCiÓn", focalidad.Descripcion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => FocalidadLuna.Crear(nombre!, null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => FocalidadLuna.Crear(new string('A', 46), null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreEnElLimite_EsValido()
    {
        var nombre = new string('A', 45);

        Assert.Equal(nombre, FocalidadLuna.Crear(nombre, null, Fecha).Nombre);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConDescripcionVacia_LaDejaNula(string? descripcion)
    {
        Assert.Null(FocalidadLuna.Crear("Monofocal", descripcion, Fecha).Descripcion);
    }

    [Fact]
    public void Crear_ConDescripcionDemasiadoLarga_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => FocalidadLuna.Crear("Monofocal", new string('A', 46), Fecha));
    }

    [Fact]
    public void Editar_ActualizaDatosYNoCambiaCamposControlados()
    {
        var focalidad = CrearValida();
        focalidad.Desactivar();

        focalidad.Editar("  Bifocal  ", null);

        Assert.Equal("Bifocal", focalidad.Nombre);
        Assert.Null(focalidad.Descripcion);
        Assert.False(focalidad.Activo);
        Assert.Equal(Fecha, focalidad.FechaCreacion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var focalidad = CrearValida();

        Assert.Throws<ReglaDeDominioException>(() => focalidad.Editar("   ", null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var focalidad = CrearValida();

        focalidad.Desactivar();
        Assert.False(focalidad.Activo);

        focalidad.Activar();
        Assert.True(focalidad.Activo);
    }
}
