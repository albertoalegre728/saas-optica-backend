using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class ClienteTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Cliente CrearNatural(string numeroDocumento = "12345678", TipoDocumento tipoDocumento = TipoDocumento.DNI)
    {
        return Cliente.Crear(
            1,
            TipoCliente.PERSONA_NATURAL,
            tipoDocumento,
            numeroDocumento,
            "Juan Carlos",
            "Pérez",
            "Gómez",
            new DateOnly(1990, 5, 20),
            10,
            Sexo.MASCULINO,
            null,
            "Av. Siempre Viva 123",
            "014567890",
            "987654321",
            "juan@optica.test",
            Fecha);
    }

    private static Cliente CrearJuridica(string numeroDocumento = "20123456789")
    {
        return Cliente.Crear(
            1,
            TipoCliente.PERSONA_JURIDICA,
            TipoDocumento.RUC,
            numeroDocumento,
            null,
            null,
            null,
            null,
            null,
            null,
            "Óptica Central S.A.C.",
            "Av. Siempre Viva 123",
            null,
            null,
            null,
            Fecha);
    }

    [Fact]
    public void Crear_PersonaNaturalConDni_RegistraActivoYNormaliza()
    {
        var cliente = Cliente.Crear(
            1,
            TipoCliente.PERSONA_NATURAL,
            TipoDocumento.DNI,
            "  12345678  ",
            "  Juan Carlos  ",
            "  Pérez  ",
            "  Gómez  ",
            new DateOnly(1990, 5, 20),
            10,
            Sexo.MASCULINO,
            "ignorado",
            "  Av. Siempre Viva 123  ",
            "  014567890  ",
            "  987654321  ",
            "  juan@optica.test  ",
            Fecha);

        Assert.Equal("12345678", cliente.NumeroDocumento);
        Assert.Equal("Juan Carlos", cliente.Nombres);
        Assert.Equal("Pérez", cliente.ApellidoPaterno);
        Assert.Equal("Gómez", cliente.ApellidoMaterno);
        Assert.Null(cliente.RazonSocial);
        Assert.Equal("Av. Siempre Viva 123", cliente.Direccion);
        Assert.True(cliente.Activo);
        Assert.Equal(Fecha, cliente.FechaCreacion);
    }

    [Fact]
    public void Crear_PersonaNaturalConCarnet_EsValidoSinFormatoRigido()
    {
        var cliente = CrearNatural("X1234567", TipoDocumento.CARNET_EXTRANJERIA);

        Assert.Equal("X1234567", cliente.NumeroDocumento);
        Assert.Equal(TipoDocumento.CARNET_EXTRANJERIA, cliente.TipoDocumento);
    }

    [Fact]
    public void Crear_PersonaJuridicaConRuc_RegistraRazonSocialYAnulaCamposNaturales()
    {
        var cliente = Cliente.Crear(
            1,
            TipoCliente.PERSONA_JURIDICA,
            TipoDocumento.RUC,
            "  20123456789  ",
            "Ignorado",
            "Ignorado",
            "Ignorado",
            new DateOnly(2000, 1, 1),
            5,
            Sexo.FEMENINO,
            "  Óptica Central S.A.C.  ",
            null,
            null,
            null,
            null,
            Fecha);

        Assert.Equal("20123456789", cliente.NumeroDocumento);
        Assert.Equal("Óptica Central S.A.C.", cliente.RazonSocial);
        Assert.Null(cliente.Nombres);
        Assert.Null(cliente.ApellidoPaterno);
        Assert.Null(cliente.ApellidoMaterno);
        Assert.Null(cliente.FechaNacimiento);
        Assert.Null(cliente.OcupacionId);
        Assert.Null(cliente.Sexo);
    }

    [Theory]
    [InlineData(TipoCliente.PERSONA_NATURAL, TipoDocumento.RUC)]
    [InlineData(TipoCliente.PERSONA_JURIDICA, TipoDocumento.DNI)]
    [InlineData(TipoCliente.PERSONA_JURIDICA, TipoDocumento.CARNET_EXTRANJERIA)]
    public void Crear_ConCombinacionInvalida_LanzaReglaDeDominioException(TipoCliente tipoCliente, TipoDocumento tipoDocumento)
    {
        Assert.Throws<ReglaDeDominioException>(() => Cliente.Crear(
            1, tipoCliente, tipoDocumento, "12345678",
            "Juan", "Pérez", "Gómez", null, null, null, "Razón", null, null, null, null, Fecha));
    }

    [Theory]
    [InlineData((TipoCliente)99)]
    public void Crear_ConTipoClienteInvalido_LanzaReglaDeDominioException(TipoCliente tipoCliente)
    {
        Assert.Throws<ReglaDeDominioException>(() => Cliente.Crear(
            1, tipoCliente, TipoDocumento.DNI, "12345678",
            "Juan", "Pérez", "Gómez", null, null, null, null, null, null, null, null, Fecha));
    }

    [Theory]
    [InlineData((TipoDocumento)99)]
    public void Crear_ConTipoDocumentoInvalido_LanzaReglaDeDominioException(TipoDocumento tipoDocumento)
    {
        Assert.Throws<ReglaDeDominioException>(() => Cliente.Crear(
            1, TipoCliente.PERSONA_NATURAL, tipoDocumento, "12345678",
            "Juan", "Pérez", "Gómez", null, null, null, null, null, null, null, null, Fecha));
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("123456789")]
    [InlineData("1234567A")]
    public void Crear_ConDniInvalido_LanzaReglaDeDominioException(string dni)
    {
        Assert.Throws<ReglaDeDominioException>(() => CrearNatural(dni));
    }

    [Theory]
    [InlineData("2012345678")]
    [InlineData("201234567890")]
    [InlineData("2012345678A")]
    public void Crear_ConRucInvalido_LanzaReglaDeDominioException(string ruc)
    {
        Assert.Throws<ReglaDeDominioException>(() => CrearJuridica(ruc));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNumeroDocumentoVacio_LanzaReglaDeDominioException(string? numero)
    {
        Assert.Throws<ReglaDeDominioException>(() => Cliente.Crear(
            1, TipoCliente.PERSONA_JURIDICA, TipoDocumento.RUC, numero!,
            null, null, null, null, null, null, "Razón", null, null, null, null, Fecha));
    }

    [Fact]
    public void Crear_PersonaNaturalSinNombres_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Cliente.Crear(
            1, TipoCliente.PERSONA_NATURAL, TipoDocumento.DNI, "12345678",
            "   ", "Pérez", "Gómez", null, null, null, null, null, null, null, null, Fecha));
    }

    [Fact]
    public void Crear_PersonaNaturalSinApellidoPaterno_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Cliente.Crear(
            1, TipoCliente.PERSONA_NATURAL, TipoDocumento.DNI, "12345678",
            "Juan", "  ", "Gómez", null, null, null, null, null, null, null, null, Fecha));
    }

    [Fact]
    public void Crear_PersonaNaturalSinApellidoMaterno_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Cliente.Crear(
            1, TipoCliente.PERSONA_NATURAL, TipoDocumento.DNI, "12345678",
            "Juan", "Pérez", "  ", null, null, null, null, null, null, null, null, Fecha));
    }

    [Fact]
    public void Crear_PersonaJuridicaSinRazonSocial_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Cliente.Crear(
            1, TipoCliente.PERSONA_JURIDICA, TipoDocumento.RUC, "20123456789",
            null, null, null, null, null, null, "   ", null, null, null, null, Fecha));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConOpcionalesVacios_LosDejaNulos(string? valor)
    {
        var cliente = Cliente.Crear(
            1, TipoCliente.PERSONA_NATURAL, TipoDocumento.DNI, "12345678",
            "Juan", "Pérez", "Gómez", null, null, null, null, valor, valor, valor, valor, Fecha);

        Assert.Null(cliente.Direccion);
        Assert.Null(cliente.Telefono);
        Assert.Null(cliente.Celular);
        Assert.Null(cliente.Email);
    }

    [Fact]
    public void Crear_ConEmailInvalido_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Cliente.Crear(
            1, TipoCliente.PERSONA_NATURAL, TipoDocumento.DNI, "12345678",
            "Juan", "Pérez", "Gómez", null, null, null, null, null, null, null, "no-es-email", Fecha));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var cliente = CrearNatural();

        cliente.Desactivar();
        Assert.False(cliente.Activo);

        cliente.Activar();
        Assert.True(cliente.Activo);
    }

    [Fact]
    public void Editar_PersonaNaturalAJuridica_RevalidaYAnulaCamposNaturales()
    {
        var cliente = CrearNatural();

        cliente.Editar(
            TipoCliente.PERSONA_JURIDICA,
            TipoDocumento.RUC,
            "20123456789",
            "Juan",
            "Pérez",
            "Gómez",
            new DateOnly(1990, 5, 20),
            10,
            Sexo.MASCULINO,
            "Óptica Central S.A.C.",
            null,
            null,
            null,
            null);

        Assert.Equal(TipoCliente.PERSONA_JURIDICA, cliente.TipoCliente);
        Assert.Equal("20123456789", cliente.NumeroDocumento);
        Assert.Equal("Óptica Central S.A.C.", cliente.RazonSocial);
        Assert.Null(cliente.Nombres);
        Assert.Null(cliente.OcupacionId);
        Assert.Equal(1, cliente.OrganizacionId);
        Assert.Equal(Fecha, cliente.FechaCreacion);
    }

    [Fact]
    public void Editar_ConCombinacionInvalida_LanzaReglaDeDominioException()
    {
        var cliente = CrearNatural();

        Assert.Throws<ReglaDeDominioException>(() => cliente.Editar(
            TipoCliente.PERSONA_NATURAL,
            TipoDocumento.RUC,
            "20123456789",
            "Juan", "Pérez", "Gómez", null, null, null, null, null, null, null, null));
    }
}
