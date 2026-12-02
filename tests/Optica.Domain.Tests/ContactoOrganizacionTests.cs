using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class ContactoOrganizacionTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static ContactoOrganizacion CrearValido(bool esPrincipal = false)
    {
        return ContactoOrganizacion.Crear(
            1,
            "Juan Carlos",
            "Pérez",
            "Gómez",
            "12345678",
            "juan@optica.test",
            "014567890",
            "987654321",
            "Gerente",
            esPrincipal,
            Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var contacto = ContactoOrganizacion.Crear(
            5,
            "  Juan Carlos  ",
            "  Pérez  ",
            "  Gómez  ",
            "  12345678  ",
            "  juan@optica.test  ",
            "  014567890  ",
            "  987654321  ",
            "  Gerente  ",
            false,
            Fecha);

        Assert.Equal(5, contacto.OrganizacionId);
        Assert.Equal("Juan Carlos", contacto.Nombres);
        Assert.Equal("Pérez", contacto.ApellidoPaterno);
        Assert.Equal("Gómez", contacto.ApellidoMaterno);
        Assert.Equal("12345678", contacto.Dni);
        Assert.Equal("juan@optica.test", contacto.Email);
        Assert.Equal("014567890", contacto.Telefono);
        Assert.Equal("987654321", contacto.Celular);
        Assert.Equal("Gerente", contacto.Cargo);
        Assert.False(contacto.EsPrincipal);
        Assert.True(contacto.Activo);
        Assert.Equal(Fecha, contacto.FechaCreacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombresVacios_LanzaReglaDeDominioException(string? nombres)
    {
        Assert.Throws<ReglaDeDominioException>(() => ContactoOrganizacion.Crear(
            1, nombres!, "Pérez", "Gómez", "12345678", null, null, null, null, false, Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConApellidoPaternoVacio_LanzaReglaDeDominioException(string? apellido)
    {
        Assert.Throws<ReglaDeDominioException>(() => ContactoOrganizacion.Crear(
            1, "Juan", apellido!, "Gómez", "12345678", null, null, null, null, false, Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConApellidoMaternoVacio_LanzaReglaDeDominioException(string? apellido)
    {
        Assert.Throws<ReglaDeDominioException>(() => ContactoOrganizacion.Crear(
            1, "Juan", "Pérez", apellido!, "12345678", null, null, null, null, false, Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConDniVacio_LanzaReglaDeDominioException(string? dni)
    {
        Assert.Throws<ReglaDeDominioException>(() => ContactoOrganizacion.Crear(
            1, "Juan", "Pérez", "Gómez", dni!, null, null, null, null, false, Fecha));
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("123456789")]
    public void Crear_ConDniLongitudIncorrecta_LanzaReglaDeDominioException(string dni)
    {
        Assert.Throws<ReglaDeDominioException>(() => ContactoOrganizacion.Crear(
            1, "Juan", "Pérez", "Gómez", dni, null, null, null, null, false, Fecha));
    }

    [Theory]
    [InlineData("1234567A")]
    [InlineData("12-45678")]
    [InlineData("ABCDEFGH")]
    public void Crear_ConDniNoNumerico_LanzaReglaDeDominioException(string dni)
    {
        Assert.Throws<ReglaDeDominioException>(() => ContactoOrganizacion.Crear(
            1, "Juan", "Pérez", "Gómez", dni, null, null, null, null, false, Fecha));
    }

    [Fact]
    public void Crear_ConEmailInvalido_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => ContactoOrganizacion.Crear(
            1, "Juan", "Pérez", "Gómez", "12345678", "no-es-email", null, null, null, false, Fecha));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConCamposOpcionalesVacios_LosDejaNulos(string? valor)
    {
        var contacto = ContactoOrganizacion.Crear(
            1, "Juan", "Pérez", "Gómez", "12345678", valor, valor, valor, valor, false, Fecha);

        Assert.Null(contacto.Email);
        Assert.Null(contacto.Telefono);
        Assert.Null(contacto.Celular);
        Assert.Null(contacto.Cargo);
    }

    [Fact]
    public void Crear_ComoPrincipal_EstableceEsPrincipal()
    {
        var contacto = CrearValido(esPrincipal: true);

        Assert.True(contacto.EsPrincipal);
    }

    [Fact]
    public void Editar_ActualizaDatosYNoCambiaIdOrganizacionActivoFechaCreacion()
    {
        var contacto = CrearValido();
        contacto.Desactivar();

        contacto.Editar("María", "López", "Díaz", "87654321", "maria@optica.test", null, null, "Jefa", true);

        Assert.Equal("María", contacto.Nombres);
        Assert.Equal("López", contacto.ApellidoPaterno);
        Assert.Equal("Díaz", contacto.ApellidoMaterno);
        Assert.Equal("87654321", contacto.Dni);
        Assert.Equal("maria@optica.test", contacto.Email);
        Assert.True(contacto.EsPrincipal);
        Assert.Equal(1, contacto.OrganizacionId);
        Assert.False(contacto.Activo);
        Assert.Equal(Fecha, contacto.FechaCreacion);
    }

    [Fact]
    public void Desactivar_CuandoEsPrincipal_DejaDeSerPrincipal()
    {
        var contacto = CrearValido(esPrincipal: true);

        contacto.Desactivar();

        Assert.False(contacto.Activo);
        Assert.False(contacto.EsPrincipal);
    }

    [Fact]
    public void Activar_NoConvierteAutomaticamenteEnPrincipal()
    {
        var contacto = CrearValido(esPrincipal: true);
        contacto.Desactivar();

        contacto.Activar();

        Assert.True(contacto.Activo);
        Assert.False(contacto.EsPrincipal);
    }
}
