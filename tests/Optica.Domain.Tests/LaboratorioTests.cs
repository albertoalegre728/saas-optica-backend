using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class LaboratorioTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConProveedorValido_CreaActivo()
    {
        var laboratorio = Laboratorio.Crear(12, Fecha);

        Assert.Equal(12, laboratorio.ProveedorId);
        Assert.True(laboratorio.Activo);
        Assert.Equal(Fecha, laboratorio.FechaCreacion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConProveedorInvalido_LanzaReglaDeDominioException(int proveedorId)
    {
        Assert.Throws<ReglaDeDominioException>(() => Laboratorio.Crear(proveedorId, Fecha));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoYConservaDatos()
    {
        var laboratorio = Laboratorio.Crear(12, Fecha);

        laboratorio.Desactivar();
        Assert.False(laboratorio.Activo);

        laboratorio.Activar();
        Assert.True(laboratorio.Activo);
        Assert.Equal(12, laboratorio.ProveedorId);
        Assert.Equal(Fecha, laboratorio.FechaCreacion);
    }
}
