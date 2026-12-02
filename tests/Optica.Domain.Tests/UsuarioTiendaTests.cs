using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class UsuarioTiendaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_CreaLaAsignacion()
    {
        var asignacion = UsuarioTienda.Crear(3, 10, 20, Fecha);

        Assert.Equal(3, asignacion.OrganizacionId);
        Assert.Equal(10, asignacion.UsuarioId);
        Assert.Equal(20, asignacion.TiendaId);
        Assert.Equal(Fecha, asignacion.FechaCreacion);
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(-1, 1, 1)]
    public void Crear_ConOrganizacionInvalida_LanzaReglaDeDominioException(
        int organizacionId, int usuarioId, int tiendaId)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => UsuarioTienda.Crear(organizacionId, usuarioId, tiendaId, Fecha));
    }

    [Theory]
    [InlineData(1, 0, 1)]
    [InlineData(1, -1, 1)]
    public void Crear_ConUsuarioInvalido_LanzaReglaDeDominioException(
        int organizacionId, int usuarioId, int tiendaId)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => UsuarioTienda.Crear(organizacionId, usuarioId, tiendaId, Fecha));
    }

    [Theory]
    [InlineData(1, 1, 0)]
    [InlineData(1, 1, -1)]
    public void Crear_ConTiendaInvalida_LanzaReglaDeDominioException(
        int organizacionId, int usuarioId, int tiendaId)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => UsuarioTienda.Crear(organizacionId, usuarioId, tiendaId, Fecha));
    }
}
