using Optica.Domain.Enums;

namespace Optica.Application.Clientes.DTOs;

public record ClienteDto(
    int Id,
    int OrganizacionId,
    TipoCliente TipoCliente,
    TipoDocumento TipoDocumento,
    string NumeroDocumento,
    string? Nombres,
    string? ApellidoPaterno,
    string? ApellidoMaterno,
    DateOnly? FechaNacimiento,
    int? OcupacionId,
    Sexo? Sexo,
    string? RazonSocial,
    string? Direccion,
    string? Telefono,
    string? Celular,
    string? Email,
    bool Activo,
    DateTimeOffset FechaCreacion);
