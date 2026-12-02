namespace Optica.Application.TiposUso.DTOs;

public record TipoUsoDto(
    int Id,
    string Nombre,
    bool Activo,
    DateTimeOffset FechaCreacion);
