using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class OrganizacionTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Organizacion CrearValida()
    {
        return Organizacion.Crear(
            "20123456789",
            "Óptica Central S.A.C.",
            "Av. Siempre Viva 123",
            "999888777",
            "988777666",
            Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivaYNormaliza()
    {
        var organizacion = Organizacion.Crear(
            "  20123456789  ",
            "  Óptica Central S.A.C.  ",
            "  Av. Siempre Viva 123  ",
            "  999888777  ",
            "  988777666  ",
            Fecha);

        Assert.Equal("20123456789", organizacion.Ruc);
        Assert.Equal("Óptica Central S.A.C.", organizacion.RazonSocial);
        Assert.Equal("Av. Siempre Viva 123", organizacion.Direccion);
        Assert.Equal("999888777", organizacion.Telefono);
        Assert.Equal("988777666", organizacion.Celular);
        Assert.True(organizacion.Activo);
        Assert.Equal(Fecha, organizacion.FechaCreacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConRucVacio_LanzaReglaDeDominioException(string? ruc)
    {
        Assert.Throws<ReglaDeDominioException>(() => Organizacion.Crear(
            ruc!, "Óptica Central S.A.C.", "Av. Siempre Viva 123", null, null, Fecha));
    }

    [Theory]
    [InlineData("1234567890")]
    [InlineData("123456789012")]
    public void Crear_ConRucLongitudIncorrecta_LanzaReglaDeDominioException(string ruc)
    {
        Assert.Throws<ReglaDeDominioException>(() => Organizacion.Crear(
            ruc, "Óptica Central S.A.C.", "Av. Siempre Viva 123", null, null, Fecha));
    }

    [Theory]
    [InlineData("1234567890A")]
    [InlineData("1234-5678-9")]
    [InlineData("ABCDEFGHIJK")]
    public void Crear_ConRucNoNumerico_LanzaReglaDeDominioException(string ruc)
    {
        Assert.Throws<ReglaDeDominioException>(() => Organizacion.Crear(
            ruc, "Óptica Central S.A.C.", "Av. Siempre Viva 123", null, null, Fecha));
    }

    [Fact]
    public void Crear_ConRazonSocialVacia_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Organizacion.Crear(
            "20123456789", "   ", "Av. Siempre Viva 123", null, null, Fecha));
    }

    [Fact]
    public void Crear_ConDireccionVacia_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Organizacion.Crear(
            "20123456789", "Óptica Central S.A.C.", "   ", null, null, Fecha));
    }

    [Fact]
    public void Crear_SinTelefonoNiCelular_LosDejaNulos()
    {
        var organizacion = Organizacion.Crear(
            "20123456789", "Óptica Central S.A.C.", "Av. Siempre Viva 123", null, null, Fecha);

        Assert.Null(organizacion.Telefono);
        Assert.Null(organizacion.Celular);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("")]
    public void Crear_ConTelefonoYCelularEnBlanco_LosDejaNulos(string valor)
    {
        var organizacion = Organizacion.Crear(
            "20123456789", "Óptica Central S.A.C.", "Av. Siempre Viva 123", valor, valor, Fecha);

        Assert.Null(organizacion.Telefono);
        Assert.Null(organizacion.Celular);
    }

    [Fact]
    public void Editar_ActualizaDatosYNoCambiaIdActivoFechaCreacion()
    {
        var organizacion = CrearValida();
        organizacion.Desactivar();

        organizacion.Editar(
            "20999999999", "Nueva Razón Social", "Nueva Dirección", "111222333", null);

        Assert.Equal("20999999999", organizacion.Ruc);
        Assert.Equal("Nueva Razón Social", organizacion.RazonSocial);
        Assert.Equal("Nueva Dirección", organizacion.Direccion);
        Assert.Equal("111222333", organizacion.Telefono);
        Assert.Null(organizacion.Celular);
        Assert.False(organizacion.Activo);
        Assert.Equal(Fecha, organizacion.FechaCreacion);
    }

    [Fact]
    public void Editar_ConRucInvalido_LanzaReglaDeDominioException()
    {
        var organizacion = CrearValida();

        Assert.Throws<ReglaDeDominioException>(() => organizacion.Editar(
            "123", "Nueva Razón Social", "Nueva Dirección", null, null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var organizacion = CrearValida();

        organizacion.Desactivar();
        Assert.False(organizacion.Activo);

        organizacion.Activar();
        Assert.True(organizacion.Activo);
    }
}
