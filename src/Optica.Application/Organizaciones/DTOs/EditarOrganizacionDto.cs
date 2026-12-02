namespace Optica.Application.Organizaciones.DTOs;

public record EditarOrganizacionDto(
    string Ruc,
    string RazonSocial,
    string Direccion,
    string? Telefono,
    string? Celular);
