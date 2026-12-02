namespace Optica.Application.MotivosAnulacionVenta.DTOs;

public record MotivoAnulacionVentaDto(
    int Id,
    string Nombre,
    bool Activo,
    DateTimeOffset FechaCreacion);
