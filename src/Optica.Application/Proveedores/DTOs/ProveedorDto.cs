namespace Optica.Application.Proveedores.DTOs;

public record ProveedorDto(
    int Id,
    string Ruc,
    string RazonSocial,
    string? NombreComercial,
    string? Direccion,
    string? Telefono,
    string? Celular,
    string? Email,
    bool Activo,
    DateTimeOffset FechaCreacion,
    bool? AsociacionActiva);
