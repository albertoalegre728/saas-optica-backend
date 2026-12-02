namespace Optica.Application.Movimientos.DTOs;

public record RegistrarIngresoDto(
    int CausaId,
    int TrabajadorId,
    string? DocumentoOrigenTipo,
    int? DocumentoOrigenId,
    string? Observacion,
    int UbicacionId,
    IReadOnlyList<DetalleMovimientoDto> Detalles);
