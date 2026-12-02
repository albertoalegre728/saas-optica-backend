using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class DisenoMonturaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static DisenoMontura CrearValido(string descripcion = "Redondo")
    {
        return DisenoMontura.Crear(descripcion, Fecha);
    }

    [Fact]
    public void Crear_ConDescripcionValida_CreaActivoYNormaliza()
    {
        var diseno = DisenoMontura.Crear("  Redondo  ", Fecha);

        Assert.Equal("Redondo", diseno.Descripcion);
        Assert.True(diseno.Activo);
        Assert.Equal(Fecha, diseno.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacion()
    {
        Assert.Equal("cuadrado", DisenoMontura.Crear("  cuadrado  ", Fecha).Descripcion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConDescripcionVacia_LanzaReglaDeDominioException(string? descripcion)
    {
        Assert.Throws<ReglaDeDominioException>(() => DisenoMontura.Crear(descripcion!, Fecha));
    }

    [Fact]
    public void Crear_ConDescripcionDemasiadoLarga_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => DisenoMontura.Crear(new string('A', 46), Fecha));
    }

    [Fact]
    public void Crear_ConDescripcionEnElLimite_EsValido()
    {
        var descripcion = new string('A', 45);

        Assert.Equal(descripcion, DisenoMontura.Crear(descripcion, Fecha).Descripcion);
    }

    [Fact]
    public void Editar_ActualizaDescripcionSinCambiarEstadoNiFecha()
    {
        var diseno = CrearValido();
        diseno.Desactivar();

        diseno.Editar("  Cuadrado  ");

        Assert.Equal("Cuadrado", diseno.Descripcion);
        Assert.False(diseno.Activo);
        Assert.Equal(Fecha, diseno.FechaCreacion);
    }

    [Fact]
    public void Editar_ConDescripcionVacia_LanzaReglaDeDominioException()
    {
        var diseno = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => diseno.Editar("   "));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoSinCambiarFecha()
    {
        var diseno = CrearValido();

        diseno.Desactivar();
        Assert.False(diseno.Activo);

        diseno.Activar();
        Assert.True(diseno.Activo);
        Assert.Equal(Fecha, diseno.FechaCreacion);
    }
}
