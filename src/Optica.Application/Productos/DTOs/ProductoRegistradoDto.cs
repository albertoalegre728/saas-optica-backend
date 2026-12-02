namespace Optica.Application.Productos.DTOs;

public record ProductoRegistradoDto(
    int Id,
    string Codigo,
    string Descripcion,
    bool Activo,
    DateTimeOffset FechaCreacion);
