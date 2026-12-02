namespace Optica.Application.EmpresasFiscales.DTOs;

public record EmpresaFiscalDto(
    int Id,
    int OrganizacionId,
    string Ruc,
    string RazonSocial,
    string? NombreComercial,
    string DireccionFiscal,
    string? Telefono,
    bool Activo,
    DateTimeOffset FechaCreacion);
