namespace Optica.Application.Movimientos.DTOs;

public record DetalleMovimientoDto(
    int ProductoId,
    int Cantidad,
    decimal PrecioCompra,
    decimal PrecioVenta);
