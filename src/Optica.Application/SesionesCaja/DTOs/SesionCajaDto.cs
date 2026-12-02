namespace Optica.Application.SesionesCaja.DTOs;

public record CierreCajaDetalleDto(
    int Id,
    int SesionCajaId,
    int MedioPagoId,
    decimal Monto);

public record SesionCajaDto(
    int Id,
    int TiendaId,
    DateTimeOffset FechaApertura,
    DateTimeOffset? FechaCierre,
    decimal EfectivoApertura,
    decimal? EfectivoContado,
    int TrabajadorId,
    int UsuarioAperturaId,
    int? UsuarioCierreId,
    string? Observacion,
    IReadOnlyList<CierreCajaDetalleDto> Detalles);
