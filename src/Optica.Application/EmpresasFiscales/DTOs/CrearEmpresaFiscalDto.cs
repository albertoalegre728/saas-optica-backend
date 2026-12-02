namespace Optica.Application.EmpresasFiscales.DTOs;

public record CrearEmpresaFiscalDto(
    string Ruc,
    string RazonSocial,
    string? NombreComercial,
    string DireccionFiscal,
    string? Telefono);
