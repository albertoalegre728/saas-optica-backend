using Optica.Domain.Enums;

namespace Optica.Application.Trabajadores.DTOs;

public record TrabajadorDto(
    int Id,
    int OrganizacionId,
    TipoDocumentoTrabajador TipoDocumento,
    string NumeroDocumento,
    string Nombres,
    string ApellidoPaterno,
    string ApellidoMaterno,
    DateOnly? FechaNacimiento,
    string? Direccion,
    string? Telefono,
    string? Celular,
    string? Email,
    string Cargo,
    Sexo? Sexo,
    DateOnly FechaIngreso,
    DateOnly? FechaCese,
    int? UsuarioId,
    bool Activo,
    DateTimeOffset FechaCreacion);
