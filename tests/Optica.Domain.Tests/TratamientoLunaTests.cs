using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class TratamientoLunaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static TratamientoLuna CrearValido(string nombre = "Antirreflejante")
    {
        return TratamientoLuna.Crear(nombre, "Tratamiento estándar", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_CreaActivoYNormaliza()
    {
        var tratamiento = TratamientoLuna.Crear("  Antirreflejante  ", "  Tratamiento estándar  ", Fecha);

        Assert.Equal("Antirreflejante", tratamiento.Nombre);
        Assert.Equal("Tratamiento estándar", tratamiento.Descripcion);
        Assert.True(tratamiento.Activo);
        Assert.Equal(Fecha, tratamiento.FechaCreacion);
    }

    [Fact]
    public void Crear_ConservaLaCapitalizacionYLosAcentos()
    {
        var tratamiento = TratamientoLuna.Crear("  Endurecido  ", "  Antiestático  ", Fecha);

        Assert.Equal("Endurecido", tratamiento.Nombre);
        Assert.Equal("Antiestático", tratamiento.Descripcion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Crear_ConNombreVacio_LanzaReglaDeDominioException(string? nombre)
    {
        Assert.Throws<ReglaDeDominioException>(() => TratamientoLuna.Crear(nombre!, null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreDemasiadoLargo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => TratamientoLuna.Crear(new string('A', 46), null, Fecha));
    }

    [Fact]
    public void Crear_ConNombreEnElLimite_EsValido()
    {
        var nombre = new string('A', 45);

        Assert.Equal(nombre, TratamientoLuna.Crear(nombre, null, Fecha).Nombre);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConDescripcionVacia_LaDejaNula(string? descripcion)
    {
        Assert.Null(TratamientoLuna.Crear("Antirreflejante", descripcion, Fecha).Descripcion);
    }

    [Fact]
    public void Crear_ConDescripcionDemasiadoLarga_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => TratamientoLuna.Crear("Antirreflejante", new string('A', 46), Fecha));
    }

    [Fact]
    public void Editar_ActualizaDatosSinCambiarEstadoNiFecha()
    {
        var tratamiento = CrearValido();
        tratamiento.Desactivar();

        tratamiento.Editar("  Blue cut  ", null);

        Assert.Equal("Blue cut", tratamiento.Nombre);
        Assert.Null(tratamiento.Descripcion);
        Assert.False(tratamiento.Activo);
        Assert.Equal(Fecha, tratamiento.FechaCreacion);
    }

    [Fact]
    public void Editar_ConNombreVacio_LanzaReglaDeDominioException()
    {
        var tratamiento = CrearValido();

        Assert.Throws<ReglaDeDominioException>(() => tratamiento.Editar("   ", null));
    }

    [Fact]
    public void Desactivar_LuegoActivar_CambiaActivoSinCambiarFecha()
    {
        var tratamiento = CrearValido();

        tratamiento.Desactivar();
        Assert.False(tratamiento.Activo);

        tratamiento.Activar();
        Assert.True(tratamiento.Activo);
        Assert.Equal(Fecha, tratamiento.FechaCreacion);
    }
}
