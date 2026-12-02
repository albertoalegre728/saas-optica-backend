namespace Optica.Application.UbicacionesInventario.DTOs;

public record UbicacionInventarioDto(
    int Id,
    string Nombre,
    int TiendaId,
    bool Activo,
    DateTimeOffset FechaCreacion);
