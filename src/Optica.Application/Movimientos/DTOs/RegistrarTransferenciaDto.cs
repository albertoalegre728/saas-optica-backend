namespace Optica.Application.Movimientos.DTOs;

public record RegistrarTransferenciaDto(
    int CausaId,
    int TrabajadorId,
    string? DocumentoOrigenTipo,
    int? DocumentoOrigenId,
    string? Observacion,
    int UbicacionOrigenId,
    int UbicacionDestinoId,
    IReadOnlyList<DetalleMovimientoDto> Detalles);
