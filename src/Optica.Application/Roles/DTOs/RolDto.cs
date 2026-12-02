namespace Optica.Application.Roles.DTOs;

public record RolDto(
    int Id,
    int OrganizacionId,
    string Nombre,
    string? Descripcion,
    bool Activo,
    DateTimeOffset FechaCreacion);
