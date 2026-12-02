using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class ProfesionalSaludTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_CreaActivo()
    {
        var profesional = ProfesionalSalud.Crear(1, 10, Fecha);

        Assert.Equal(1, profesional.OrganizacionId);
        Assert.Equal(10, profesional.TrabajadorId);
        Assert.True(profesional.Activo);
        Assert.Equal(Fecha, profesional.FechaCreacion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConOrganizacionInvalida_LanzaReglaDeDominioException(int organizacionId)
    {
        Assert.Throws<ReglaDeDominioException>(() => ProfesionalSalud.Crear(organizacionId, 10, Fecha));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConTrabajadorInvalido_LanzaReglaDeDominioException(int trabajadorId)
    {
        Assert.Throws<ReglaDeDominioException>(() => ProfesionalSalud.Crear(1, trabajadorId, Fecha));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoYConservaDatos()
    {
        var profesional = ProfesionalSalud.Crear(1, 10, Fecha);

        profesional.Desactivar();
        Assert.False(profesional.Activo);

        profesional.Activar();
        Assert.True(profesional.Activo);
        Assert.Equal(10, profesional.TrabajadorId);
        Assert.Equal(Fecha, profesional.FechaCreacion);
    }
}
