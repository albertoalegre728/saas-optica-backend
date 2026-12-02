using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class VentaTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static Venta Crear()
    {
        return Venta.Crear(1, 2, 3, 4, "V001", 100, 190m, null, "  observación  ", Fecha);
    }

    [Fact]
    public void Crear_ConDatosValidos_IniciaPendienteYActiva()
    {
        var venta = Crear();

        Assert.Equal(1, venta.ClienteId);
        Assert.Equal(2, venta.TrabajadorId);
        Assert.Equal(3, venta.TiendaId);
        Assert.Equal(4, venta.SesionCajaId);
        Assert.Equal("V001", venta.Serie);
        Assert.Equal(100, venta.Numero);
        Assert.Equal(190m, venta.Total);
        Assert.Equal(EstadoOrden.Pendiente, venta.EstadoOrden);
        Assert.True(venta.Activo);
        Assert.Equal("observación", venta.Observacion);
        Assert.Null(venta.MotivoAnulacionVentaId);
        Assert.Null(venta.MotivoAnulacionOtro);
    }

    [Fact]
    public void Crear_ConSerieVacia_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Venta.Crear(
            1, 2, 3, 4, "   ", 1, 0m, null, null, Fecha));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConNumeroInvalido_LanzaReglaDeDominioException(long numero)
    {
        Assert.Throws<ReglaDeDominioException>(() => Venta.Crear(
            1, 2, 3, 4, "V001", numero, 0m, null, null, Fecha));
    }

    [Fact]
    public void Crear_ConTotalNegativo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Venta.Crear(
            1, 2, 3, 4, "V001", 1, -1m, null, null, Fecha));
    }

    [Fact]
    public void CambiarEstado_ActualizaElEstado()
    {
        var venta = Crear();

        venta.CambiarEstado(EstadoOrden.Preparado);
        Assert.Equal(EstadoOrden.Preparado, venta.EstadoOrden);

        venta.CambiarEstado(EstadoOrden.Entregado);
        Assert.Equal(EstadoOrden.Entregado, venta.EstadoOrden);
    }

    [Fact]
    public void Anular_ConMotivoDeCatalogo_DesactivaYRegistraMotivo()
    {
        var venta = Crear();

        venta.Anular(5, null);

        Assert.False(venta.Activo);
        Assert.Equal(5, venta.MotivoAnulacionVentaId);
        Assert.Null(venta.MotivoAnulacionOtro);
    }

    [Fact]
    public void Anular_ConMotivoOtro_DesactivaYRegistraTexto()
    {
        var venta = Crear();

        venta.Anular(null, "  error del cliente  ");

        Assert.False(venta.Activo);
        Assert.Null(venta.MotivoAnulacionVentaId);
        Assert.Equal("error del cliente", venta.MotivoAnulacionOtro);
    }

    [Fact]
    public void Anular_SinMotivo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Crear().Anular(null, null));
    }

    [Fact]
    public void Anular_ConAmbosMotivos_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Crear().Anular(1, "otro"));
    }

    [Fact]
    public void Anular_DosVeces_LanzaReglaDeDominioException()
    {
        var venta = Crear();
        venta.Anular(1, null);

        Assert.Throws<ReglaDeDominioException>(() => venta.Anular(1, null));
    }
}

public class DetalleVentaTests
{
    [Fact]
    public void CalcularLinea_CalculaImporteYUtilidad()
    {
        var (importe, utilidad) = DetalleVenta.CalcularLinea(2, 100m, 50m, 10m);

        Assert.Equal(190m, importe);
        Assert.Equal(90m, utilidad);
    }

    [Fact]
    public void CalcularLinea_PermiteUtilidadNegativa()
    {
        var (importe, utilidad) = DetalleVenta.CalcularLinea(1, 40m, 50m, 0m);

        Assert.Equal(40m, importe);
        Assert.Equal(-10m, utilidad);
    }

    [Fact]
    public void CalcularLinea_ConDescuentoMayorAlBruto_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(
            () => DetalleVenta.CalcularLinea(1, 10m, 5m, 11m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CalcularLinea_ConCantidadInvalida_LanzaReglaDeDominioException(int cantidad)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => DetalleVenta.CalcularLinea(cantidad, 10m, 5m, 0m));
    }

    [Fact]
    public void Crear_GuardaSnapshotsYCalculos()
    {
        var detalle = DetalleVenta.Crear(
            1, 2, "  Montura  ", 2, 100m, 50m, 10m);

        Assert.Equal(1, detalle.VentaId);
        Assert.Equal(2, detalle.ProductoId);
        Assert.Equal("Montura", detalle.Descripcion);
        Assert.Equal(2, detalle.Cantidad);
        Assert.Equal(100m, detalle.PrecioUnitario);
        Assert.Equal(50m, detalle.PrecioCostoUnitario);
        Assert.Equal(10m, detalle.Descuento);
        Assert.Equal(190m, detalle.Importe);
        Assert.Equal(90m, detalle.Utilidad);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Crear_ConDescripcionVacia_LanzaReglaDeDominioException(string descripcion)
    {
        Assert.Throws<ReglaDeDominioException>(
            () => DetalleVenta.Crear(1, 2, descripcion, 1, 10m, 5m, 0m));
    }
}
