namespace Optica.Application.MaterialesLuna.DTOs;

public record MaterialLunaDto(
    int Id,
    string Nombre,
    string? Descripcion,
    bool Activo,
    DateTimeOffset FechaCreacion);
