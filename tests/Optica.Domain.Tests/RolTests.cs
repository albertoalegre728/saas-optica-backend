using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class RolTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Rol CrearValido()
    {
        return Rol.Crear(1, "Administrador", "Acceso total", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var rol = Rol.Crear(1, "  Administrador  ", "  Acceso total  ", Fecha);

        Assert.Equal("Administrador", rol.Nombre);
        Assert.Equal("Acceso total", rol.Descripcion);
        Assert.True(rol.Activo);
        Assert.Equal(Fecha, rol.FechaCreacion);
        Assert.Equal(1, rol.OrganizacionId);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacionDelNombre()
    {
        var rol = Rol.Crear(1, "  aDmInIsTrAdOr  ", null, Fecha);

        Assert.Equal("aDmInIsTrAdOr", rol.Nombre);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => Rol.Crear(1, nombre!, null, Fecha));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConDescripcionVacia_LaDejaNula(string? descripcion)
    {
        var rol = Rol.Crear(1, "Administrador", descripcion, Fecha);

        Assert.Null(rol.Descripcion);
    }

    [Fact]
    public void Editar_ActualizaNombreYDescripcionSinCambiarIdOrganizacionFechaCreacion()
    {
        var rol = CrearValido();
        rol.Desactivar();

        rol.Editar("  Supervisor  ", "  Nueva descripción  ");

        Assert.Equal("Supervisor", rol.Nombre);
        Assert.Equal("Nueva descripción", rol.Descripcion);
        Assert.Equal(1, rol.OrganizacionId);
        Assert.Equal(Fecha, rol.FechaCreacion);
    }

    [Fact]
    public void Editar_ConDescripcionVacia_LaDejaNula()
    {
        var rol = CrearValido();

        rol.Editar("Supervisor", "   ");

        Assert.Null(rol.Descripcion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var rol = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => rol.Editar("  ", null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoYConservaDatos()
    {
        var rol = CrearValido();

        rol.Desactivar();
        Assert.False(rol.Activo);
        Assert.Equal("Administrador", rol.Nombre);

        rol.Activar();
        Assert.True(rol.Activo);
    }
}
