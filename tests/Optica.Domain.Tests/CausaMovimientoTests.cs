using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class CausaMovimientoTests
{
    [Fact]
    public void Crear_ConDescripcionValida_NormalizaMayusculasYActiva()
    {
        var causa = CausaMovimiento.Crear("  Compra directa  ");

        Assert.Equal("COMPRA DIRECTA", causa.Descripcion);
        Assert.True(causa.Activo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConDescripcionVacia_LanzaReglaDeDominioException(string? descripcion)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => CausaMovimiento.Crear(descripcion!));
    }

    [Fact]
    public void Editar_NormalizaYConservaEstado()
    {
        var causa = CausaMovimiento.Crear("COMPRA DIRECTA");
        causa.Desactivar();

        causa.Editar("  venta de productos  ");

        Assert.Equal("VENTA DE PRODUCTOS", causa.Descripcion);
        Assert.False(causa.Activo);
    }

    [Fact]
    public void DesactivarYActivar_CambianEstado()
    {
        var causa = CausaMovimiento.Crear("MERMA");

        causa.Desactivar();
        Assert.False(causa.Activo);

        causa.Activar();
        Assert.True(causa.Activo);
    }
}
