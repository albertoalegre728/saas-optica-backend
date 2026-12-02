using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class MedioPagoTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConNombreValido_NormalizaSinCambiarCapitalizacion()
    {
        var medio = MedioPago.Crear("  Visa Debito  ", Fecha);

        Assert.Equal("Visa Debito", medio.Nombre);
        Assert.True(medio.Activo);
        Assert.Equal(Fecha, medio.FechaCreacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => MedioPago.Crear(nombre!, Fecha));
    }

    [Fact]
    public void Editar_ConservaEstadoYFecha()
    {
        var medio = MedioPago.Crear("Efectivo", Fecha);
        medio.Desactivar();

        medio.Editar("  Caja  ");

        Assert.Equal("Caja", medio.Nombre);
        Assert.False(medio.Activo);
        Assert.Equal(Fecha, medio.FechaCreacion);
    }

    [Fact]
    public void DesactivarYActivar_CambianEstado()
    {
        var medio = MedioPago.Crear("Yape", Fecha);

        medio.Desactivar();
        Assert.False(medio.Activo);

        medio.Activar();
        Assert.True(medio.Activo);
    }
}
