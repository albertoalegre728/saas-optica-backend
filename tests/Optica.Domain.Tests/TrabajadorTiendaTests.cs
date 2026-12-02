using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class TrabajadorTiendaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_CreaActivaYVigente()
    {
        var asignacion = TrabajadorTienda.Crear(1, 10, 20, new DateOnly(2026, 1, 15), Fecha);

        Assert.Equal(1, asignacion.OrganizacionId);
        Assert.Equal(10, asignacion.TrabajadorId);
        Assert.Equal(20, asignacion.TiendaId);
        Assert.Equal(new DateOnly(2026, 1, 15), asignacion.FechaInicio);
        Assert.Null(asignacion.FechaFin);
        Assert.True(asignacion.Activo);
        Assert.Equal(Fecha, asignacion.FechaCreacion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConTrabajadorInvalido_LanzaReglaDeDominioException(int trabajadorId)
    {
        Assert.Throws<ReglaDeDominioException>(() => TrabajadorTienda.Crear(1, trabajadorId, 20, new DateOnly(2026, 1, 15), Fecha));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConTiendaInvalida_LanzaReglaDeDominioException(int tiendaId)
    {
        Assert.Throws<ReglaDeDominioException>(() => TrabajadorTienda.Crear(1, 10, tiendaId, new DateOnly(2026, 1, 15), Fecha));
    }

    [Fact]
    public void Finalizar_MarcaInactivaYRegistraFechaFin()
    {
        var asignacion = TrabajadorTienda.Crear(1, 10, 20, new DateOnly(2026, 1, 15), Fecha);

        asignacion.Finalizar(new DateOnly(2026, 6, 30));

        Assert.False(asignacion.Activo);
        Assert.Equal(new DateOnly(2026, 6, 30), asignacion.FechaFin);
    }

    [Fact]
    public void Reactivar_LimpiaFechaFinYVuelveAVigente()
    {
        var asignacion = TrabajadorTienda.Crear(1, 10, 20, new DateOnly(2026, 1, 15), Fecha);
        asignacion.Finalizar(new DateOnly(2026, 6, 30));

        asignacion.Reactivar();

        Assert.True(asignacion.Activo);
        Assert.Null(asignacion.FechaFin);
    }
}
