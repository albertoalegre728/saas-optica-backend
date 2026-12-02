namespace Optica.Application.Proveedores.DTOs;

public record ActualizarProveedorDto(
    string Ruc,
    string RazonSocial,
    string? NombreComercial,
    string? Direccion,
    string? Telefono,
    string? Celular,
    string? Email);
