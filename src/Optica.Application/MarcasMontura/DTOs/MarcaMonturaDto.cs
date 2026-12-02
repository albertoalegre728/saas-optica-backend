namespace Optica.Application.MarcasMontura.DTOs;

public record MarcaMonturaDto(
    int Id,
    string Nombre,
    bool Activo,
    DateTimeOffset FechaCreacion);
