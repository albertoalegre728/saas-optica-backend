using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class ProveedorTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Proveedor CrearValido(string ruc = "20123456789")
    {
        return Proveedor.Crear(ruc, "GRUPO OPTICO S.A.C.", "OPTICA VISIÓN", "Av. Grau 123", "073300000", "999888777", "prov@optica.test", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var proveedor = Proveedor.Crear(
            "  20123456789  ", "  GRUPO OPTICO S.A.C.  ", "  OPTICA VISIÓN  ", "  Av. Grau 123  ",
            "  073300000  ", "  999888777  ", "  Prov@Optica.TEST  ", Fecha);

        Assert.Equal("20123456789", proveedor.Ruc);
        Assert.Equal("GRUPO OPTICO S.A.C.", proveedor.RazonSocial);
        Assert.Equal("OPTICA VISIÓN", proveedor.NombreComercial);
        Assert.Equal("Av. Grau 123", proveedor.Direccion);
        Assert.Equal("073300000", proveedor.Telefono);
        Assert.Equal("999888777", proveedor.Celular);
        Assert.Equal("Prov@Optica.TEST", proveedor.Email);
        Assert.True(proveedor.Activo);
        Assert.Equal(Fecha, proveedor.FechaCreacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConRucVacio_LanzaReglaDeDominioException(string? ruc)
    {
        Assert.Throws<ReglaDeDominioException>(() => Proveedor.Crear(ruc!, "Razón", null, null, null, null, null, Fecha));
    }

    [Theory]
    [InlineData("2012345678")]
    [InlineData("201234567890")]
    [InlineData("2012345678A")]
    [InlineData("20123-456789")]
    public void Crear_ConRucInvalido_LanzaReglaDeDominioException(string ruc)
    {
        Assert.Throws<ReglaDeDominioException>(() => Proveedor.Crear(ruc, "Razón", null, null, null, null, null, Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConRazonSocialVacia_LanzaReglaDeDominioException(string? razon)
    {
        Assert.Throws<ReglaDeDominioException>(() => Proveedor.Crear("20123456789", razon!, null, null, null, null, null, Fecha));
    }

    [Fact]
    public void Crear_ConEmailInvalido_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Proveedor.Crear("20123456789", "Razón", null, null, null, null, "no-es-email", Fecha));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConOpcionalesVacios_LosDejaNulos(string? valor)
    {
        var proveedor = Proveedor.Crear("20123456789", "Razón", valor, valor, valor, valor, valor, Fecha);

        Assert.Null(proveedor.NombreComercial);
        Assert.Null(proveedor.Direccion);
        Assert.Null(proveedor.Telefono);
        Assert.Null(proveedor.Celular);
        Assert.Null(proveedor.Email);
    }

    [Fact]
    public void Editar_ActualizaDatosYNoCambiaIdActivoFechaCreacion()
    {
        var proveedor = CrearValido();
        proveedor.Desactivar();

        proveedor.Editar("20999999999", "NUEVA RAZÓN", null, null, null, null, null);

        Assert.Equal("20999999999", proveedor.Ruc);
        Assert.Equal("NUEVA RAZÓN", proveedor.RazonSocial);
        Assert.False(proveedor.Activo);
        Assert.Equal(Fecha, proveedor.FechaCreacion);
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var proveedor = CrearValido();

        proveedor.Desactivar();
        Assert.False(proveedor.Activo);

        proveedor.Activar();
        Assert.True(proveedor.Activo);
    }
}
