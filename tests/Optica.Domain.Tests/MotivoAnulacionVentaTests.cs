using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class MotivoAnulacionVentaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConNombreValido_NormalizaSinCambiarCapitalizacion()
    {
        var motivo = MotivoAnulacionVenta.Crear("  Error de cobro  ", Fecha);

        Assert.Equal("Error de cobro", motivo.Nombre);
        Assert.True(motivo.Activo);
        Assert.Equal(Fecha, motivo.FechaCreacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => MotivoAnulacionVenta.Crear(nombre!, Fecha));
    }

    [Fact]
    public void Editar_ConservaEstadoYFecha()
    {
        var motivo = MotivoAnulacionVenta.Crear("Duplicado", Fecha);
        motivo.Desactivar();

        motivo.Editar("  Otro motivo  ");

        Assert.Equal("Otro motivo", motivo.Nombre);
        Assert.False(motivo.Activo);
        Assert.Equal(Fecha, motivo.FechaCreacion);
    }

    [Fact]
    public void DesactivarYActivar_CambianEstado()
    {
        var motivo = MotivoAnulacionVenta.Crear("Error de cobro", Fecha);

        motivo.Desactivar();
        Assert.False(motivo.Activo);

        motivo.Activar();
        Assert.True(motivo.Activo);
    }
}
