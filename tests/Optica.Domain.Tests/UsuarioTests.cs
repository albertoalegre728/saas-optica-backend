using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class UsuarioTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Usuario CrearValido()
    {
        return Usuario.Crear(1, "Admin", "admin@optica.test", "hash", "Administrador", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var usuario = Usuario.Crear(
            1, "  Admin  ", "  Admin@Optica.TEST  ", "hash", "  Administrador  ", Fecha);

        Assert.Equal("Admin", usuario.Username);
        Assert.Equal("admin@optica.test", usuario.Email);
        Assert.Equal("hash", usuario.PasswordHash);
        Assert.Equal("Administrador", usuario.Nombre);
        Assert.True(usuario.Activo);
        Assert.Equal(Fecha, usuario.FechaCreacion);
        Assert.Equal(1, usuario.OrganizacionId);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacionDelUsername()
    {
        var usuario = Usuario.Crear(1, "  aDmIn  ", "a@b.com", "hash", "Nombre", Fecha);

        Assert.Equal("aDmIn", usuario.Username);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConUsernameVacio_LanzaReglaDeDominioException(string? username)
    {
        Assert.Throws<ReglaDeDominioException>(() => Usuario.Crear(1, username!, "a@b.com", "hash", "Nombre", Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("no-es-email")]
    public void Crear_ConEmailInvalido_LanzaReglaDeDominioException(string? email)
    {
        Assert.Throws<ReglaDeDominioException>(() => Usuario.Crear(1, "Admin", email!, "hash", "Nombre", Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => Usuario.Crear(1, "Admin", "a@b.com", "hash", nombre!, Fecha));
    }

    [Fact]
    public void Crear_ConPasswordHashVacio_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Usuario.Crear(1, "Admin", "a@b.com", "  ", "Nombre", Fecha));
    }

    [Fact]
    public void Editar_ActualizaDatosYNoCambiaIdOrganizacionFechaCreacionNiPasswordHash()
    {
        var usuario = CrearValido();
        usuario.Desactivar();

        usuario.Editar("  Root  ", "  nuevo@mail.com  ", "  Luis  ");

        Assert.Equal("Root", usuario.Username);
        Assert.Equal("nuevo@mail.com", usuario.Email);
        Assert.Equal("Luis", usuario.Nombre);
        Assert.Equal("hash", usuario.PasswordHash);
        Assert.Equal(1, usuario.OrganizacionId);
        Assert.False(usuario.Activo);
        Assert.Equal(Fecha, usuario.FechaCreacion);
    }

    [Fact]
    public void EstablecerPasswordHash_ActualizaElHash()
    {
        var usuario = CrearValido();

        usuario.EstablecerPasswordHash("nuevo-hash");

        Assert.Equal("nuevo-hash", usuario.PasswordHash);
    }

    [Fact]
    public void EstablecerPasswordHash_ConValorVacio_LanzaReglaDeDominioException()
    {
        var usuario = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => usuario.EstablecerPasswordHash("  "));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var usuario = CrearValido();

        usuario.Desactivar();
        Assert.False(usuario.Activo);

        usuario.Activar();
        Assert.True(usuario.Activo);
    }
}
