using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class SesionCajaTests
{
    private static readonly DateTimeOffset Apertura = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);

    private static SesionCaja Abrir()
    {
        return SesionCaja.Abrir(1, 2, 3, 100m, "  turno mañana  ", Apertura);
    }

    [Fact]
    public void Abrir_ConDatosValidos_CreaSesionAbierta()
    {
        var sesion = Abrir();

        Assert.Equal(1, sesion.TiendaId);
        Assert.Equal(2, sesion.TrabajadorId);
        Assert.Equal(3, sesion.UsuarioAperturaId);
        Assert.Equal(100m, sesion.EfectivoApertura);
        Assert.Equal("turno mañana", sesion.Observacion);
        Assert.Null(sesion.FechaCierre);
        Assert.Null(sesion.EfectivoContado);
        Assert.Null(sesion.UsuarioCierreId);
    }

    [Theory]
    [InlineData(0, 2, 3)]
    [InlineData(1, 0, 3)]
    [InlineData(1, 2, 0)]
    public void Abrir_ConIdentificadoresInvalidos_LanzaReglaDeDominioException(
        int tiendaId, int trabajadorId, int usuarioAperturaId)
    {
        Assert.Throws<ReglaDeDominioException>(() => SesionCaja.Abrir(
            tiendaId, trabajadorId, usuarioAperturaId, 0m, null, Apertura));
    }

    [Fact]
    public void Abrir_ConEfectivoNegativo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => SesionCaja.Abrir(
            1, 2, 3, -1m, null, Apertura));
    }

    [Fact]
    public void Cerrar_EstableceCierreYConservaCamposDeApertura()
    {
        var sesion = Abrir();
        var cierre = Apertura.AddHours(8);

        sesion.Cerrar(cierre, 9, 150m);

        Assert.Equal(cierre, sesion.FechaCierre);
        Assert.Equal(9, sesion.UsuarioCierreId);
        Assert.Equal(150m, sesion.EfectivoContado);
        Assert.Equal(Apertura, sesion.FechaApertura);
        Assert.Equal(100m, sesion.EfectivoApertura);
        Assert.Equal(1, sesion.TiendaId);
    }

    [Fact]
    public void Cerrar_DosVeces_LanzaReglaDeDominioException()
    {
        var sesion = Abrir();
        sesion.Cerrar(Apertura.AddHours(1), 9);

        Assert.Throws<ReglaDeDominioException>(
            () => sesion.Cerrar(Apertura.AddHours(2), 9));
    }

    [Fact]
    public void Cerrar_ConFechaAnteriorALaApertura_LanzaReglaDeDominioException()
    {
        var sesion = Abrir();

        Assert.Throws<ReglaDeDominioException>(
            () => sesion.Cerrar(Apertura.AddMinutes(-1), 9));
    }

    [Fact]
    public void Cerrar_ConEfectivoContadoNegativo_LanzaReglaDeDominioException()
    {
        var sesion = Abrir();

        Assert.Throws<ReglaDeDominioException>(
            () => sesion.Cerrar(Apertura.AddHours(1), 9, -1m));
    }
}

public class CierreCajaDetalleTests
{
    [Fact]
    public void Crear_ConDatosValidos_CreaElDetalle()
    {
        var detalle = CierreCajaDetalle.Crear(1, 2, 50m);

        Assert.Equal(1, detalle.SesionCajaId);
        Assert.Equal(2, detalle.MedioPagoId);
        Assert.Equal(50m, detalle.Monto);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    public void Crear_ConIdentificadoresInvalidos_LanzaReglaDeDominioException(
        int sesionId, int medioPagoId)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => CierreCajaDetalle.Crear(sesionId, medioPagoId, 10m));
    }

    [Fact]
    public void Crear_ConMontoNegativo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => CierreCajaDetalle.Crear(1, 1, -1m));
    }
}
