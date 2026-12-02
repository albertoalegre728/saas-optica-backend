namespace Optica.Application.MediosPago.DTOs;

public record MedioPagoDto(
    int Id,
    string Nombre,
    bool Activo,
    DateTimeOffset FechaCreacion);
