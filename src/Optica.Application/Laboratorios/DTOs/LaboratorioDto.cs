namespace Optica.Application.Laboratorios.DTOs;

public record LaboratorioDto(
    int Id,
    int ProveedorId,
    string RazonSocial,
    string Ruc,
    string? NombreComercial,
    bool Activo,
    DateTimeOffset FechaCreacion);
