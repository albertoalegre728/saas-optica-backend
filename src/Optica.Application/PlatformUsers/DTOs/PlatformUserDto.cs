namespace Optica.Application.PlatformUsers.DTOs;

public record PlatformUserDto(
    int Id,
    string Username,
    string Email,
    string Nombre,
    bool Activo,
    DateTimeOffset FechaCreacion);
