namespace Optica.Application.TratamientosLuna.DTOs;

public record TratamientoLunaDto(
    int Id,
    string Nombre,
    string? Descripcion,
    bool Activo,
    DateTimeOffset FechaCreacion);
