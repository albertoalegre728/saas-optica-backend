using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class EmpresaFiscalTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static EmpresaFiscal CrearValida()
    {
        return EmpresaFiscal.Crear(
            1,
            "20123456789",
            "GRUPO OPTICO C.T. SOCIEDAD ANONIMA CERRADA",
            "OPTICA BUENA VISION",
            "Av. Grau 123",
            "073300000",
            Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivaYNormaliza()
    {
        var empresa = EmpresaFiscal.Crear(
            1,
            "  20123456789  ",
            "  GRUPO OPTICO C.T. S.A.C.  ",
            "  OPTICA BUENA VISION  ",
            "  Av. Grau 123  ",
            "  073300000  ",
            Fecha);

        Assert.Equal("20123456789", empresa.Ruc);
        Assert.Equal("GRUPO OPTICO C.T. S.A.C.", empresa.RazonSocial);
        Assert.Equal("OPTICA BUENA VISION", empresa.NombreComercial);
        Assert.Equal("Av. Grau 123", empresa.DireccionFiscal);
        Assert.Equal("073300000", empresa.Telefono);
        Assert.True(empresa.Activo);
        Assert.Equal(Fecha, empresa.FechaCreacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConRucVacio_LanzaReglaDeDominioException(string? ruc)
    {
        Assert.Throws<ReglaDeDominioException>(() => EmpresaFiscal.Crear(
            1, ruc!, "Razón Social", null, "Dirección Fiscal", null, Fecha));
    }

    [Theory]
    [InlineData("2012345678")]
    [InlineData("201234567890")]
    [InlineData("2012345678A")]
    [InlineData("20123-456789")]
    public void Crear_ConRucInvalido_LanzaReglaDeDominioException(string ruc)
    {
        Assert.Throws<ReglaDeDominioException>(() => EmpresaFiscal.Crear(
            1, ruc, "Razón Social", null, "Dirección Fiscal", null, Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConRazonSocialVacia_LanzaReglaDeDominioException(string? razonSocial)
    {
        Assert.Throws<ReglaDeDominioException>(() => EmpresaFiscal.Crear(
            1, "20123456789", razonSocial!, null, "Dirección Fiscal", null, Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConDireccionFiscalVacia_LanzaReglaDeDominioException(string? direccion)
    {
        Assert.Throws<ReglaDeDominioException>(() => EmpresaFiscal.Crear(
            1, "20123456789", "Razón Social", null, direccion!, null, Fecha));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConNombreComercialYTelefonoVacios_LosDejaNulos(string? valor)
    {
        var empresa = EmpresaFiscal.Crear(
            1, "20123456789", "Razón Social", valor, "Dirección Fiscal", valor, Fecha);

        Assert.Null(empresa.NombreComercial);
        Assert.Null(empresa.Telefono);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacion()
    {
        var empresa = EmpresaFiscal.Crear(
            1, "20123456789", "gRuPo OpTiCo", "oPtIcA", "direccion", null, Fecha);

        Assert.Equal("gRuPo OpTiCo", empresa.RazonSocial);
        Assert.Equal("oPtIcA", empresa.NombreComercial);
    }

    [Fact]
    public void Editar_ActualizaDatosYNoCambiaIdOrganizacionFechaCreacion()
    {
        var empresa = CrearValida();
        empresa.Desactivar();

        empresa.Editar("20999999999", "Nueva Razón", "Nuevo Nombre", "Nueva Dirección", null);

        Assert.Equal("20999999999", empresa.Ruc);
        Assert.Equal("Nueva Razón", empresa.RazonSocial);
        Assert.Equal("Nuevo Nombre", empresa.NombreComercial);
        Assert.Equal("Nueva Dirección", empresa.DireccionFiscal);
        Assert.Null(empresa.Telefono);
        Assert.Equal(1, empresa.OrganizacionId);
        Assert.Equal(Fecha, empresa.FechaCreacion);
    }

    [Fact]
    public void Editar_ConRucInvalido_LanzaReglaDeDominioException()
    {
        var empresa = CrearValida();

        Assert.Throws<ReglaDeDominioException>(() => empresa.Editar(
            "123", "Razón", null, "Dirección", null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var empresa = CrearValida();

        empresa.Desactivar();
        Assert.False(empresa.Activo);

        empresa.Activar();
        Assert.True(empresa.Activo);
    }
}
