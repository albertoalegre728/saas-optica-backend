namespace Optica.Application.EmpresasFiscales.DTOs;

public record EditarEmpresaFiscalDto(
    string Ruc,
    string RazonSocial,
    string? NombreComercial,
    string DireccionFiscal,
    string? Telefono);
