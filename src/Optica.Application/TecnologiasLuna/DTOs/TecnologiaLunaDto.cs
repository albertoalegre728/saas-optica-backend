namespace Optica.Application.TecnologiasLuna.DTOs;

public record TecnologiaLunaDto(
    int Id,
    string Nombre,
    string? Descripcion,
    bool Activo,
    DateTimeOffset FechaCreacion);
