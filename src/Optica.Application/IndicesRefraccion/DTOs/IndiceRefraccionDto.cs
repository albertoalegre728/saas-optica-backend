namespace Optica.Application.IndicesRefraccion.DTOs;

public record IndiceRefraccionDto(
    int Id,
    string Nombre,
    string? Descripcion,
    bool Activo,
    DateTimeOffset FechaCreacion);
