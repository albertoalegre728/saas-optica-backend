using Optica.Application.Common.Exceptions;
using Optica.Application.Laboratorios.DTOs;
using Optica.Application.Proveedores;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Laboratorios;

public class LaboratorioService
{
    private readonly ILaboratorioRepository _repositorio;
    private readonly IProveedorRepository _proveedores;

    public LaboratorioService(ILaboratorioRepository repositorio, IProveedorRepository proveedores)
    {
        _repositorio = repositorio;
        _proveedores = proveedores;
    }

    public async Task<LaboratorioDto> CrearAsync(int proveedorId, CancellationToken ct = default)
    {
        var proveedor = await _proveedores.ObtenerPorIdAsync(proveedorId, ct)
            ?? throw new NoEncontradoException($"No se encontró el proveedor con id {proveedorId}.");

        if (!proveedor.Activo)
        {
            throw new ReglaDeDominioException(
                "No se puede registrar como laboratorio un proveedor inactivo globalmente.");
        }

        if (await _repositorio.ExisteProveedorAsync(proveedorId, ct))
        {
            throw new ConflictoException("El proveedor ya está registrado como laboratorio.");
        }

        var laboratorio = Laboratorio.Crear(proveedorId, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(laboratorio, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(laboratorio, proveedor);
    }

    public async Task<IReadOnlyList<LaboratorioDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var laboratorios = await _repositorio.ListarAsync(activo, ct);

        if (laboratorios.Count == 0)
        {
            return Array.Empty<LaboratorioDto>();
        }

        var ids = laboratorios.Select(l => l.ProveedorId).Distinct().ToArray();
        var proveedores = (await _proveedores.ObtenerPorIdsAsync(ids, ct)).ToDictionary(p => p.Id);

        return laboratorios
            .Where(l => proveedores.ContainsKey(l.ProveedorId))
            .Select(l => AMapear(l, proveedores[l.ProveedorId]))
            .ToList();
    }

    public async Task<LaboratorioDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var laboratorio = await ObtenerLaboratorioAsync(id, ct);
        var proveedor = await _proveedores.ObtenerPorIdAsync(laboratorio.ProveedorId, ct)
            ?? throw new NoEncontradoException($"No se encontró el proveedor con id {laboratorio.ProveedorId}.");

        return AMapear(laboratorio, proveedor);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var laboratorio = await ObtenerLaboratorioAsync(id, ct);
        laboratorio.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var laboratorio = await ObtenerLaboratorioAsync(id, ct);

        var proveedor = await _proveedores.ObtenerPorIdAsync(laboratorio.ProveedorId, ct)
            ?? throw new NoEncontradoException($"No se encontró el proveedor con id {laboratorio.ProveedorId}.");

        if (!proveedor.Activo)
        {
            throw new ReglaDeDominioException(
                "No se puede reactivar el laboratorio: el proveedor está inactivo globalmente.");
        }

        laboratorio.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<Laboratorio> ObtenerLaboratorioAsync(int id, CancellationToken ct)
    {
        var laboratorio = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (laboratorio is null)
        {
            throw new NoEncontradoException($"No se encontró el laboratorio con id {id}.");
        }

        return laboratorio;
    }

    private static LaboratorioDto AMapear(Laboratorio laboratorio, Proveedor proveedor)
    {
        return new LaboratorioDto(
            laboratorio.Id,
            laboratorio.ProveedorId,
            proveedor.RazonSocial,
            proveedor.Ruc,
            proveedor.NombreComercial,
            laboratorio.Activo,
            laboratorio.FechaCreacion);
    }
}
