using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Tests;

public class MovimientoTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Crear_ConDatosValidos_CreaElMovimiento()
    {
        var movimiento = Movimiento.Crear(
            1, TipoMovimiento.INGRESO, 2, 3, 4, null, null, "  observación  ", Fecha);

        Assert.Equal(1, movimiento.OrganizacionId);
        Assert.Equal(TipoMovimiento.INGRESO, movimiento.TipoMovimiento);
        Assert.Equal(2, movimiento.CausaId);
        Assert.Equal(3, movimiento.TrabajadorId);
        Assert.Equal(4, movimiento.UsuarioId);
        Assert.Null(movimiento.DocumentoOrigenTipo);
        Assert.Null(movimiento.DocumentoOrigenId);
        Assert.Equal("observación", movimiento.Observacion);
        Assert.Equal(Fecha, movimiento.FechaHora);
    }

    [Fact]
    public void Crear_ConDocumentoOrigenCompleto_EsValido()
    {
        var movimiento = Movimiento.Crear(
            1, TipoMovimiento.SALIDA, 2, 3, 4, "  VENTA  ", 99, null, Fecha);

        Assert.Equal("VENTA", movimiento.DocumentoOrigenTipo);
        Assert.Equal(99, movimiento.DocumentoOrigenId);
    }

    [Fact]
    public void Crear_ConSoloUnCampoDeDocumentoOrigen_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Movimiento.Crear(
            1, TipoMovimiento.SALIDA, 2, 3, 4, "VENTA", null, null, Fecha));

        Assert.Throws<ReglaDeDominioException>(() => Movimiento.Crear(
            1, TipoMovimiento.SALIDA, 2, 3, 4, null, 99, null, Fecha));
    }

    [Fact]
    public void Crear_ConTipoInvalido_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => Movimiento.Crear(
            1, (TipoMovimiento)99, 2, 3, 4, null, null, null, Fecha));
    }

    [Theory]
    [InlineData(0, 2, 3, 4)]
    [InlineData(1, 0, 3, 4)]
    [InlineData(1, 2, 0, 4)]
    [InlineData(1, 2, 3, 0)]
    public void Crear_ConIdentificadoresInvalidos_LanzaReglaDeDominioException(
        int organizacionId, int causaId, int trabajadorId, int usuarioId)
    {
        Assert.Throws<ReglaDeDominioException>(() => Movimiento.Crear(
            organizacionId, TipoMovimiento.INGRESO, causaId, trabajadorId, usuarioId,
            null, null, null, Fecha));
    }
}

public class MovimientoDetalleTests
{
    [Fact]
    public void Crear_ConDatosValidos_CreaElDetalle()
    {
        var detalle = MovimientoDetalle.Crear(
            1, 2, 3, SentidoMovimiento.ENTRADA, 5, 50m, 100m);

        Assert.Equal(1, detalle.MovimientoId);
        Assert.Equal(2, detalle.ProductoId);
        Assert.Equal(3, detalle.UbicacionId);
        Assert.Equal(SentidoMovimiento.ENTRADA, detalle.Sentido);
        Assert.Equal(5, detalle.Cantidad);
        Assert.Equal(50m, detalle.PrecioCompra);
        Assert.Equal(100m, detalle.PrecioVenta);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Crear_ConCantidadNoPositiva_LanzaReglaDeDominioException(int cantidad)
    {
        Assert.Throws<ReglaDeDominioException>(() => MovimientoDetalle.Crear(
            1, 2, 3, SentidoMovimiento.ENTRADA, cantidad, 50m, 100m));
    }

    [Fact]
    public void Crear_ConPrecioNegativo_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => MovimientoDetalle.Crear(
            1, 2, 3, SentidoMovimiento.SALIDA, 1, -1m, 100m));
    }

    [Fact]
    public void Crear_ConSentidoInvalido_LanzaReglaDeDominioException()
    {
        Assert.Throws<ReglaDeDominioException>(() => MovimientoDetalle.Crear(
            1, 2, 3, (SentidoMovimiento)99, 1, 50m, 100m));
    }
}

public class InventarioTests
{
    [Fact]
    public void Crear_ConDatosValidos_IniciaEnCero()
    {
        var inventario = Inventario.Crear(1, 2, 3);

        Assert.Equal(1, inventario.OrganizacionId);
        Assert.Equal(2, inventario.ProductoId);
        Assert.Equal(3, inventario.UbicacionId);
        Assert.Equal(0, inventario.Cantidad);
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 0, 1)]
    [InlineData(1, 1, 0)]
    public void Crear_ConIdentificadoresInvalidos_LanzaReglaDeDominioException(
        int organizacionId, int productoId, int ubicacionId)
    {
        Assert.Throws<ReglaDeDominioException>(() =>
            Inventario.Crear(organizacionId, productoId, ubicacionId));
    }
}
