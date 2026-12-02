namespace Optica.Application.UsuarioRoles.DTOs;

public record UsuarioRolDto(
    int Id,
    int UsuarioId,
    int RolId,
    DateTimeOffset FechaCreacion);
