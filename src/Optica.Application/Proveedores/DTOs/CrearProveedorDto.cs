namespace Optica.Application.Proveedores.DTOs;

public record CrearProveedorDto(
    string Ruc,
    string RazonSocial,
    string? NombreComercial,
    string? Direccion,
    string? Telefono,
    string? Celular,
    string? Email);
