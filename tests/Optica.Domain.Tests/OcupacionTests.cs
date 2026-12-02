using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class OcupacionTests
{
    [Fact]
    public void Crear_ConNombreValido_RegistraActivaYNormalizaElNombre()
    {
        var ocupacion = Ocupacion.Crear("  Abogado  ");

        Assert.Equal("Abogado", ocupacion.Nombre);
        Assert.True(ocupacion.Activo);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => Ocupacion.Crear(nombre!));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaElEstado()
    {
        var ocupacion = Ocupacion.Crear("Abogado");

        ocupacion.Desactivar();
        Assert.False(ocupacion.Activo);

        ocupacion.Activar();
        Assert.True(ocupacion.Activo);
    }

    [Fact]
    public void CambiarNombre_ConNombreValido_ActualizaElNombre()
    {
        var ocupacion = Ocupacion.Crear("Abogado");

        ocupacion.CambiarNombre("  Médico  ");

        Assert.Equal("Médico", ocupacion.Nombre);
    }

    [Fact]
    public void CambiarNombre_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var ocupacion = Ocupacion.Crear("Abogado");

        Assert.Throws<ReglaDeDominioException>(() => ocupacion.CambiarNombre(" "));
    }
}
