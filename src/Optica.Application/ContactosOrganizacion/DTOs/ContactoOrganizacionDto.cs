namespace Optica.Application.ContactosOrganizacion.DTOs;

public record ContactoOrganizacionDto(
    int Id,
    int OrganizacionId,
    string Nombres,
    string ApellidoPaterno,
    string ApellidoMaterno,
    string Dni,
    string? Email,
    string? Telefono,
    string? Celular,
    string? Cargo,
    bool EsPrincipal,
    bool Activo,
    DateTimeOffset FechaCreacion);
