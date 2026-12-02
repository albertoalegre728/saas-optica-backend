namespace Optica.Application.Tiendas.DTOs;

public record TiendaDto(
    int Id,
    int OrganizacionId,
    string Nombre,
    string Direccion,
    string? Telefono,
    string? Celular,
    bool Activo,
    DateTimeOffset FechaCreacion);
