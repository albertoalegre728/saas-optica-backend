using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class MovimientoDetalle
{
    public int Id { get; private set; }

    public int MovimientoId { get; private set; }

    public int ProductoId { get; private set; }

    public int UbicacionId { get; private set; }

    public SentidoMovimiento Sentido { get; private set; }

    public int Cantidad { get; private set; }

    public decimal PrecioCompra { get; private set; }

    public decimal PrecioVenta { get; private set; }

    private MovimientoDetalle()
    {
    }

    public static MovimientoDetalle Crear(
        int movimientoId,
        int productoId,
        int ubicacionId,
        SentidoMovimiento sentido,
        int cantidad,
        decimal precioCompra,
        decimal precioVenta)
    {
        if (movimientoId <= 0 || productoId <= 0 || ubicacionId <= 0)
        {
            throw new ReglaDeDominioException(
                "El movimiento, el producto y la ubicación del detalle son obligatorios.");
        }

        if (!Enum.IsDefined(sentido))
        {
            throw new ReglaDeDominioException("El sentido del movimiento no es válido.");
        }

        if (cantidad <= 0)
        {
            throw new ReglaDeDominioException("La cantidad debe ser un entero mayor que cero.");
        }

        if (precioCompra < 0 || precioVenta < 0)
        {
            throw new ReglaDeDominioException(
                "Los precios históricos no pueden ser negativos.");
        }

        return new MovimientoDetalle
        {
            MovimientoId = movimientoId,
            ProductoId = productoId,
            UbicacionId = ubicacionId,
            Sentido = sentido,
            Cantidad = cantidad,
            PrecioCompra = precioCompra,
            PrecioVenta = precioVenta
        };
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
