using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class UsuarioRolTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_RegistraLaAsignacion()
    {
        var asignacion = UsuarioRol.Crear(1, 10, 20, Fecha);

        Assert.Equal(1, asignacion.OrganizacionId);
        Assert.Equal(10, asignacion.UsuarioId);
        Assert.Equal(20, asignacion.RolId);
        Assert.Equal(Fecha, asignacion.FechaCreacion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConOrganizacionInvalida_LanzaReglaDeDominioException(int organizacionId)
    {
        Assert.Throws<ReglaDeDominioException>(() => UsuarioRol.Crear(organizacionId, 10, 20, Fecha));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConUsuarioInvalido_LanzaReglaDeDominioException(int usuarioId)
    {
        Assert.Throws<ReglaDeDominioException>(() => UsuarioRol.Crear(1, usuarioId, 20, Fecha));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConRolInvalido_LanzaReglaDeDominioException(int rolId)
    {
        Assert.Throws<ReglaDeDominioException>(() => UsuarioRol.Crear(1, 10, rolId, Fecha));
    }
}
