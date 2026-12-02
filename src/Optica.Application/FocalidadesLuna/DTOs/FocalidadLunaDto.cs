namespace Optica.Application.FocalidadesLuna.DTOs;

public record FocalidadLunaDto(
    int Id,
    string Nombre,
    string? Descripcion,
    bool Activo,
    DateTimeOffset FechaCreacion);
