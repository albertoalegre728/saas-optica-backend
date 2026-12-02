namespace Optica.Application.Organizaciones.DTOs;

public record CrearOrganizacionDto(
    string Ruc,
    string RazonSocial,
    string Direccion,
    string? Telefono,
    string? Celular);
