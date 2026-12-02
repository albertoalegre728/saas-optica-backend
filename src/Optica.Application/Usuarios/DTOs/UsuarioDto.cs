namespace Optica.Application.Usuarios.DTOs;

public record UsuarioDto(
    int Id,
    int OrganizacionId,
    string Username,
    string Email,
    string Nombre,
    bool Activo,
    DateTimeOffset FechaCreacion);
