using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class PlatformUserTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_RegistraActivoYNormaliza()
    {
        var usuario = PlatformUser.Crear("  Admin  ", "  Admin@Optica.COM ", "hash", "  Ana  ", Fecha);

        Assert.Equal("Admin", usuario.Username);
        Assert.Equal("admin@optica.com", usuario.Email);
        Assert.Equal("hash", usuario.PasswordHash);
        Assert.Equal("Ana", usuario.Nombre);
        Assert.True(usuario.Activo);
        Assert.Equal(Fecha, usuario.FechaCreacion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConUsernameVacio_LanzaReglaDeDominioException(string? username)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => PlatformUser.Crear(username!, "a@b.com", "hash", "Ana", Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    [InlineData("no-es-un-email")]
    [InlineData("sin-arroba")]
    public void Crear_ConEmailInvalido_LanzaReglaDeDominioException(string? email)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => PlatformUser.Crear("admin", email!, "hash", "Ana", Fecha));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => PlatformUser.Crear("admin", "a@b.com", "hash", nombre!, Fecha));
    }

    [Fact]
    public void Crear_ConPasswordHashVacio_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => PlatformUser.Crear("admin", "a@b.com", "  ", "Ana", Fecha));
    }

    [Fact]
    public void EditarDatos_ActualizaYNormaliza()
    {
        var usuario = PlatformUser.Crear("admin", "a@b.com", "hash", "Ana", Fecha);

        usuario.EditarDatos("  Root  ", " NUEVO@MAIL.COM ", "  Luis  ");

        Assert.Equal("Root", usuario.Username);
        Assert.Equal("nuevo@mail.com", usuario.Email);
        Assert.Equal("Luis", usuario.Nombre);
    }

    [Fact]
    public void EditarDatos_NoModificaFechaCreacionNiPasswordHash()
    {
        var usuario = PlatformUser.Crear("admin", "a@b.com", "hash", "Ana", Fecha);

        usuario.EditarDatos("root", "nuevo@mail.com", "Luis");

        Assert.Equal(Fecha, usuario.FechaCreacion);
        Assert.Equal("hash", usuario.PasswordHash);
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var usuario = PlatformUser.Crear("admin", "a@b.com", "hash", "Ana", Fecha);

        usuario.Desactivar();
        Assert.False(usuario.Activo);

        usuario.Activar();
        Assert.True(usuario.Activo);
    }
}
