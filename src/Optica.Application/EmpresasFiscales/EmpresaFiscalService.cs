using Optica.Application.Common.Exceptions;
using Optica.Application.EmpresasFiscales.DTOs;
using Optica.Application.Organizaciones;
using Optica.Domain.Entities;

namespace Optica.Application.EmpresasFiscales;

public class EmpresaFiscalService
{
    private readonly IEmpresaFiscalRepository _repositorio;
    private readonly IOrganizacionRepository _organizaciones;

    public EmpresaFiscalService(
        IEmpresaFiscalRepository repositorio,
        IOrganizacionRepository organizaciones)
    {
        _repositorio = repositorio;
        _organizaciones = organizaciones;
    }

    public async Task<EmpresaFiscalDto> ObtenerAsync(int organizacionId, CancellationToken ct = default)
    {
        var empresa = await ObtenerExistenteAsync(organizacionId, ct);

        return AMapear(empresa);
    }

    public async Task<EmpresaFiscalDto> CrearAsync(
        int organizacionId, CrearEmpresaFiscalDto solicitud, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        if (await _repositorio.ObtenerPorOrganizacionAsync(organizacionId, ct) is not null)
        {
            throw new ConflictoException("La organización ya tiene una empresa fiscal registrada.");
        }

        var ruc = EmpresaFiscal.NormalizarRuc(solicitud.Ruc);

        if (await _repositorio.ExisteRucAsync(ruc, null, ct))
        {
            throw new ConflictoException($"Ya existe una empresa fiscal con el RUC '{ruc}'.");
        }

        var empresa = EmpresaFiscal.Crear(
            organizacionId,
            ruc,
            solicitud.RazonSocial,
            solicitud.NombreComercial,
            solicitud.DireccionFiscal,
            solicitud.Telefono,
            DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(empresa, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(empresa);
    }

    public async Task<EmpresaFiscalDto> EditarAsync(
        int organizacionId, EditarEmpresaFiscalDto solicitud, CancellationToken ct = default)
    {
        var empresa = await ObtenerExistenteAsync(organizacionId, ct);
        var ruc = EmpresaFiscal.NormalizarRuc(solicitud.Ruc);

        if (await _repositorio.ExisteRucAsync(ruc, empresa.Id, ct))
        {
            throw new ConflictoException($"Ya existe una empresa fiscal con el RUC '{ruc}'.");
        }

        empresa.Editar(
            ruc,
            solicitud.RazonSocial,
            solicitud.NombreComercial,
            solicitud.DireccionFiscal,
            solicitud.Telefono);

        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(empresa);
    }

    public async Task DesactivarAsync(int organizacionId, CancellationToken ct = default)
    {
        var empresa = await ObtenerExistenteAsync(organizacionId, ct);
        empresa.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int organizacionId, CancellationToken ct = default)
    {
        var empresa = await ObtenerExistenteAsync(organizacionId, ct);
        empresa.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task AsegurarOrganizacionAsync(int organizacionId, CancellationToken ct)
    {
        var organizacion = await _organizaciones.ObtenerPorIdAsync(organizacionId, ct);

        if (organizacion is null)
        {
            throw new NoEncontradoException($"No se encontró la organización con id {organizacionId}.");
        }
    }

    private async Task<EmpresaFiscal> ObtenerExistenteAsync(int organizacionId, CancellationToken ct)
    {
        var empresa = await _repositorio.ObtenerPorOrganizacionAsync(organizacionId, ct);

        if (empresa is null)
        {
            throw new NoEncontradoException(
                $"No se encontró la empresa fiscal de la organización con id {organizacionId}.");
        }

        return empresa;
    }

    private static EmpresaFiscalDto AMapear(EmpresaFiscal empresa)
    {
        return new EmpresaFiscalDto(
            empresa.Id,
            empresa.OrganizacionId,
            empresa.Ruc,
            empresa.RazonSocial,
            empresa.NombreComercial,
            empresa.DireccionFiscal,
            empresa.Telefono,
            empresa.Activo,
            empresa.FechaCreacion);
    }
}
