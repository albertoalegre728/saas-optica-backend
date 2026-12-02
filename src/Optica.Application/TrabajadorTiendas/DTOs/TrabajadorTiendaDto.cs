namespace Optica.Application.TrabajadorTiendas.DTOs;

public record TrabajadorTiendaDto(
    int Id,
    int TrabajadorId,
    int TiendaId,
    DateOnly FechaInicio,
    DateOnly? FechaFin,
    bool Activo,
    DateTimeOffset FechaCreacion);
