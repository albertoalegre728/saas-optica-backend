namespace Optica.Application.Ventas.DTOs;

public record RegistrarVentaDto(
    int ClienteId,
    int TrabajadorId,
    DateTimeOffset? FechaEntrega,
    string? Observacion,
    IReadOnlyList<DetalleVentaRequestDto> Detalles);
