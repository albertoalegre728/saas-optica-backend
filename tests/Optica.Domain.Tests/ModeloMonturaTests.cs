using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class ModeloMonturaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static ModeloMontura CrearValido(string nombre = "Aviador", int marcaId = 1)
    {
        return ModeloMontura.Crear(nombre, marcaId, Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var modelo = ModeloMontura.Crear("  Aviador  ", 7, Fecha);

        Assert.Equal("Aviador", modelo.Nombre);
        Assert.Equal(7, modelo.MarcaId);
        Assert.True(modelo.Activo);
        Assert.Equal(Fecha, modelo.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacion()
    {
        Assert.Equal("aviador", ModeloMontura.Crear("  aviador  ", 1, Fecha).Nombre);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => ModeloMontura.Crear(nombre!, 1, Fecha));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => ModeloMontura.Crear(new string('A', 46), 1, Fecha));
    }

    [Fact]
    public void Crear_ConNombreEnElLimite_EsValido()
    {
        var nombre = new string('A', 45);

        Assert.Equal(nombre, ModeloMontura.Crear(nombre, 1, Fecha).Nombre);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConMarcaInvalida_LanzaReglaDeDominioException(int marcaId)
    {
        Assert.Throws<ReglaDeDominioException>(() => ModeloMontura.Crear("Aviador", marcaId, Fecha));
    }

    [Fact]
    public void Editar_ActualizaNombreYMarcaSinCambiarEstadoNiFecha()
    {
        var modelo = CrearValido();
        modelo.Desactivar();

        modelo.Editar("  Wayfarer  ", 9);

        Assert.Equal("Wayfarer", modelo.Nombre);
        Assert.Equal(9, modelo.MarcaId);
        Assert.False(modelo.Activo);
        Assert.Equal(Fecha, modelo.FechaCreacion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var modelo = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => modelo.Editar("   ", 1));
    }

    [Fact]
    public void Editar_ConMarcaInvalida_LanzaReglaDeDominioException()
    {
        var modelo = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => modelo.Editar("Aviador", 0));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoSinCambiarFecha()
    {
        var modelo = CrearValido();

        modelo.Desactivar();
        Assert.False(modelo.Activo);

        modelo.Activar();
        Assert.True(modelo.Activo);
        Assert.Equal(Fecha, modelo.FechaCreacion);
    }
}
