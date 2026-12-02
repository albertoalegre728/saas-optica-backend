using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class TrabajadorTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Trabajador CrearValido(TipoDocumentoTrabajador tipo = TipoDocumentoTrabajador.DNI, string numero = "45568554")
    {
        return Trabajador.Crear(
            1, tipo, numero, "Juan", "Pérez", "Gómez",
            new DateOnly(1990, 5, 20), "Av. Grau 123", "073300000", "999888777",
            "Juan@Optica.TEST", "Vendedor", Sexo.MASCULINO, new DateOnly(2024, 1, 15), Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var trabajador = Trabajador.Crear(
            1, TipoDocumentoTrabajador.DNI, "  45568554  ", "  Juan  ", "  Pérez  ", "  Gómez  ",
            new DateOnly(1990, 5, 20), "  Av. Grau 123  ", "  073300000  ", "  999888777  ",
            "  Juan@Optica.TEST  ", "  Vendedor  ", Sexo.MASCULINO, new DateOnly(2024, 1, 15), Fecha);

        Assert.Equal("45568554", trabajador.NumeroDocumento);
        Assert.Equal("Juan", trabajador.Nombres);
        Assert.Equal("Pérez", trabajador.ApellidoPaterno);
        Assert.Equal("Gómez", trabajador.ApellidoMaterno);
        Assert.Equal("juan@optica.test", trabajador.Email);
        Assert.Equal("Vendedor", trabajador.Cargo);
        Assert.Equal(new DateOnly(2024, 1, 15), trabajador.FechaIngreso);
        Assert.True(trabajador.Activo);
        Assert.Null(trabajador.FechaCese);
        Assert.Null(trabajador.UsuarioId);
        Assert.Equal(Fecha, trabajador.FechaCreacion);
    }

    [Fact]
    public void Crear_ConCarnetDeExtranjeria_EsValidoSinFormatoRigido()
    {
        var trabajador = CrearValido(TipoDocumentoTrabajador.CARNET_EXTRANJERIA, "X1234567");

        Assert.Equal("X1234567", trabajador.NumeroDocumento);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConDocumentoVacio_LanzaReglaDeDominioException(string? numero)
    {
        Assert.Throws<ReglaDeDominioException>(() => CrearValido(TipoDocumentoTrabajador.DNI, numero!));
    }

    [Theory]
    [InlineData("1234567")]
    [InlineData("123456789")]
    [InlineData("1234567A")]
    public void Crear_ConDniInvalido_LanzaReglaDeDominioException(string numero)
    {
        Assert.Throws<ReglaDeDominioException>(() => CrearValido(TipoDocumentoTrabajador.DNI, numero));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombresVacio_LanzaReglaDeDominioException(string? nombres)
    {
        Assert.Throws<ReglaDeDominioException>(() => Trabajador.Crear(
            1, TipoDocumentoTrabajador.DNI, "45568554", nombres!, "Pérez", "Gómez", null, null, null, null, null,
            "Vendedor", null, new DateOnly(2024, 1, 15), Fecha));
    }

    [Fact]
    public void Crear_ConCargoVacio_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Trabajador.Crear(
            1, TipoDocumentoTrabajador.DNI, "45568554", "Juan", "Pérez", "Gómez", null, null, null, null, null,
            "  ", null, new DateOnly(2024, 1, 15), Fecha));
    }

    [Theory]
    [InlineData((Sexo)99)]
    public void Crear_ConSexoInvalido_LanzaReglaDeDominioException(Sexo sexo)
    {
        Assert.Throws<ReglaDeDominioException>(() => Trabajador.Crear(
            1, TipoDocumentoTrabajador.DNI, "45568554", "Juan", "Pérez", "Gómez", null, null, null, null, null,
            "Vendedor", sexo, new DateOnly(2024, 1, 15), Fecha));
    }

    [Fact]
    public void Crear_ConEmailInvalido_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Trabajador.Crear(
            1, TipoDocumentoTrabajador.DNI, "45568554", "Juan", "Pérez", "Gómez", null, null, null, null,
            "no-es-email", "Vendedor", null, new DateOnly(2024, 1, 15), Fecha));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConOpcionalesVacios_LosDejaNulos(string? valor)
    {
        var trabajador = Trabajador.Crear(
            1, TipoDocumentoTrabajador.DNI, "45568554", "Juan", "Pérez", "Gómez", null,
            valor, valor, valor, valor, "Vendedor", null, new DateOnly(2024, 1, 15), Fecha);

        Assert.Null(trabajador.Direccion);
        Assert.Null(trabajador.Telefono);
        Assert.Null(trabajador.Celular);
        Assert.Null(trabajador.Email);
    }

    [Fact]
    public void Desactivar_RegistraFechaCeseYMarcaInactivo()
    {
        var trabajador = CrearValido();

        trabajador.Desactivar(new DateOnly(2026, 6, 30));

        Assert.False(trabajador.Activo);
        Assert.Equal(new DateOnly(2026, 6, 30), trabajador.FechaCese);
    }

    [Fact]
    public void Activar_LimpiaLaFechaCese()
    {
        var trabajador = CrearValido();
        trabajador.Desactivar(new DateOnly(2026, 6, 30));

        trabajador.Activar();

        Assert.True(trabajador.Activo);
        Assert.Null(trabajador.FechaCese);
    }

    [Fact]
    public void AsociarYDesasociarUsuario_ActualizaLaRelacion()
    {
        var trabajador = CrearValido();

        trabajador.AsociarUsuario(15);
        Assert.Equal(15, trabajador.UsuarioId);

        trabajador.DesasociarUsuario();
        Assert.Null(trabajador.UsuarioId);
    }

    [Fact]
    public void Editar_ActualizaDatosYNoCambiaCamposControlados()
    {
        var trabajador = CrearValido();
        trabajador.AsociarUsuario(15);
        trabajador.Desactivar(new DateOnly(2026, 6, 30));

        trabajador.Editar(
            TipoDocumentoTrabajador.DNI, "87654321", "María", "López", "Díaz",
            null, null, null, null, "maria@optica.test", "Supervisor", Sexo.FEMENINO, new DateOnly(2024, 2, 1));

        Assert.Equal("87654321", trabajador.NumeroDocumento);
        Assert.Equal("María", trabajador.Nombres);
        Assert.Equal("Supervisor", trabajador.Cargo);
        Assert.Equal(1, trabajador.OrganizacionId);
        Assert.Equal(15, trabajador.UsuarioId);
        Assert.False(trabajador.Activo);
        Assert.Equal(new DateOnly(2026, 6, 30), trabajador.FechaCese);
        Assert.Equal(Fecha, trabajador.FechaCreacion);
    }
}
