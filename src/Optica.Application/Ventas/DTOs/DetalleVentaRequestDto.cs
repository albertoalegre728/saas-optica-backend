namespace Optica.Application.Ventas.DTOs;

public record DetalleVentaRequestDto(
    int ProductoId,
    string Descripcion,
    int Cantidad,
    decimal PrecioUnitario,
    decimal Descuento);
