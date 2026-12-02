using Optica.Domain.Enums;

namespace Optica.Application.Movimientos.DTOs;

public record MovimientoDetalleDto(
    int Id,
    int ProductoId,
    int UbicacionId,
    SentidoMovimiento Sentido,
    int Cantidad,
    decimal PrecioCompra,
    decimal PrecioVenta);

public record MovimientoDto(
    int Id,
    int OrganizacionId,
    DateTimeOffset FechaHora,
    TipoMovimiento TipoMovimiento,
    int CausaId,
    int TrabajadorId,
    int UsuarioId,
    string? DocumentoOrigenTipo,
    int? DocumentoOrigenId,
    string? Observacion,
    IReadOnlyList<MovimientoDetalleDto> Detalles);
