namespace Optica.Application.CorrelativosVenta.DTOs;

public record CorrelativoVentaDto(
    int Id,
    int TiendaId,
    string Serie,
    long UltimoNumero,
    bool Activo,
    DateTimeOffset FechaCreacion);
