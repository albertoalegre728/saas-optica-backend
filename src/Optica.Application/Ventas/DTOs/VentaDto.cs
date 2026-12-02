using Optica.Domain.Enums;

namespace Optica.Application.Ventas.DTOs;

public record DetalleVentaDto(
    int Id,
    int ProductoId,
    string Descripcion,
    int Cantidad,
    decimal PrecioUnitario,
    decimal PrecioCostoUnitario,
    decimal Descuento,
    decimal Importe,
    decimal Utilidad);

public record VentaDto(
    int Id,
    DateTimeOffset Fecha,
    DateTimeOffset? FechaEntrega,
    int ClienteId,
    int TrabajadorId,
    int TiendaId,
    int SesionCajaId,
    string Serie,
    long Numero,
    decimal Total,
    EstadoOrden EstadoOrden,
    bool Activo,
    string? Observacion,
    int? MotivoAnulacionVentaId,
    string? MotivoAnulacionOtro,
    IReadOnlyList<DetalleVentaDto> Detalles);
