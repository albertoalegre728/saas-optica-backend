using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class MarcaMonturaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static MarcaMontura CrearValido(string nombre = "Ray-Ban")
    {
        return MarcaMontura.Crear(nombre, Fecha);
    }

    [Fact]
    public void Crear_ConNombreValido_CreaActivoYNormaliza()
    {
        var marca = MarcaMontura.Crear("  Ray-Ban  ", Fecha);

        Assert.Equal("Ray-Ban", marca.Nombre);
        Assert.True(marca.Activo);
        Assert.Equal(Fecha, marca.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacion()
    {
        var marca = MarcaMontura.Crear("  oakley  ", Fecha);

        Assert.Equal("oakley", marca.Nombre);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => MarcaMontura.Crear(nombre!, Fecha));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => MarcaMontura.Crear(new string('A', 46), Fecha));
    }

    [Fact]
    public void Crear_ConNombreEnElLimite_EsValido()
    {
        var nombre = new string('A', 45);

        Assert.Equal(nombre, MarcaMontura.Crear(nombre, Fecha).Nombre);
    }

    [Fact]
    public void Editar_ActualizaNombreSinCambiarEstadoNiFecha()
    {
        var marca = CrearValido();
        marca.Desactivar();

        marca.Editar("  Oakley  ");

        Assert.Equal("Oakley", marca.Nombre);
        Assert.False(marca.Activo);
        Assert.Equal(Fecha, marca.FechaCreacion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var marca = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => marca.Editar("   "));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoSinCambiarFecha()
    {
        var marca = CrearValido();

        marca.Desactivar();
        Assert.False(marca.Activo);

        marca.Activar();
        Assert.True(marca.Activo);
        Assert.Equal(Fecha, marca.FechaCreacion);
    }
}
