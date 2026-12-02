namespace Optica.Application.ProfesionalesSalud.DTOs;

public record ProfesionalSaludDto(
    int Id,
    int OrganizacionId,
    int TrabajadorId,
    bool Activo,
    DateTimeOffset FechaCreacion);
