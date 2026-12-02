namespace Optica.Application.Familias.DTOs;

public record FamiliaDto(
    int Id,
    string Nombre,
    string? Descripcion,
    bool Activo,
    DateTimeOffset FechaCreacion);
