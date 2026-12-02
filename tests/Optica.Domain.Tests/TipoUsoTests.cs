using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class TipoUsoTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static TipoUso CrearValido(string nombre = "Diario")
    {
        return TipoUso.Crear(nombre, Fecha);
    }

    [Fact]
    public void Crear_ConNombreValido_CreaActivoYNormaliza()
    {
        var tipoUso = TipoUso.Crear("  Diario  ", Fecha);

        Assert.Equal("Diario", tipoUso.Nombre);
        Assert.True(tipoUso.Activo);
        Assert.Equal(Fecha, tipoUso.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacion()
    {
        var tipoUso = TipoUso.Crear("  dIaRiO  ", Fecha);

        Assert.Equal("dIaRiO", tipoUso.Nombre);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => TipoUso.Crear(nombre!, Fecha));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        var nombre = new string('A', TipoUso.LongitudMaximaNombre + 1);

        Assert.Throws<ReglaDeDominioException>(() => TipoUso.Crear(nombre, Fecha));
    }

    [Fact]
    public void Crear_ConNombreEnElLimite_EsValido()
    {
        var nombre = new string('A', TipoUso.LongitudMaximaNombre);

        var tipoUso = TipoUso.Crear(nombre, Fecha);

        Assert.Equal(nombre, tipoUso.Nombre);
    }

    [Fact]
    public void Editar_ConNombreValido_ActualizaYNormaliza()
    {
        var tipoUso = CrearValido();

        tipoUso.Editar("  Mensual  ");

        Assert.Equal("Mensual", tipoUso.Nombre);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var tipoUso = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => tipoUso.Editar("   "));
    }

    [Fact]
    public void Editar_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        var tipoUso = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => tipoUso.Editar(new string('A', TipoUso.LongitudMaximaNombre + 1)));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivo()
    {
        var tipoUso = CrearValido();

        tipoUso.Desactivar();
        Assert.False(tipoUso.Activo);

        tipoUso.Activar();
        Assert.True(tipoUso.Activo);
    }
}
