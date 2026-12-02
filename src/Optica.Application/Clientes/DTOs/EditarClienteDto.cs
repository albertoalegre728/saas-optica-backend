using Optica.Domain.Enums;

namespace Optica.Application.Clientes.DTOs;

public record EditarClienteDto(
    TipoCliente? TipoCliente,
    TipoDocumento? TipoDocumento,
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
    string? Email);
