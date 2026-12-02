namespace Optica.Application.DisenosMontura.DTOs;

public record DisenoMonturaDto(
    int Id,
    string Descripcion,
    bool Activo,
    DateTimeOffset FechaCreacion);
