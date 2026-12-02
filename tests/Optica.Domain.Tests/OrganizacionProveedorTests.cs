using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class OrganizacionProveedorTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_CreaActiva()
    {
        var asociacion = OrganizacionProveedor.Crear(1, 10, Fecha);

        Assert.Equal(1, asociacion.OrganizacionId);
        Assert.Equal(10, asociacion.ProveedorId);
        Assert.True(asociacion.Activo);
        Assert.Equal(Fecha, asociacion.FechaAsociacion);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConOrganizacionInvalida_LanzaReglaDeDominioException(int organizacionId)
    {
        Assert.Throws<ReglaDeDominioException>(() => OrganizacionProveedor.Crear(organizacionId, 10, Fecha));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConProveedorInvalido_LanzaReglaDeDominioException(int proveedorId)
    {
        Assert.Throws<ReglaDeDominioException>(() => OrganizacionProveedor.Crear(1, proveedorId, Fecha));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var asociacion = OrganizacionProveedor.Crear(1, 10, Fecha);

        asociacion.Desactivar();
        Assert.False(asociacion.Activo);

        asociacion.Activar();
        Assert.True(asociacion.Activo);
    }
}
