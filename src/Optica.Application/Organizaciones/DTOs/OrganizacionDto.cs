namespace Optica.Application.Organizaciones.DTOs;

public record OrganizacionDto(
    int Id,
    string Ruc,
    string RazonSocial,
    string Direccion,
    string? Telefono,
    string? Celular,
    bool Activo,
    DateTimeOffset FechaCreacion);
