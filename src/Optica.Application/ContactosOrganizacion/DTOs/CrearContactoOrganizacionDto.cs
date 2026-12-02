namespace Optica.Application.ContactosOrganizacion.DTOs;

public record CrearContactoOrganizacionDto(
    string Nombres,
    string ApellidoPaterno,
    string ApellidoMaterno,
    string Dni,
    string? Email,
    string? Telefono,
    string? Celular,
    string? Cargo,
    bool EsPrincipal);
