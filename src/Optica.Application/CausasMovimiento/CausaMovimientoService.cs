using Optica.Application.CausasMovimiento.DTOs;
using Optica.Application.Common.Exceptions;
using Optica.Domain.Entities;

namespace Optica.Application.CausasMovimiento;

public class CausaMovimientoService
{
    private readonly ICausaMovimientoRepository _repositorio;

    public CausaMovimientoService(ICausaMovimientoRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<CausaMovimientoDto>> ListarAsync(
        bool? activo, CancellationToken ct = default)
    {
        var causas = await _repositorio.ListarAsync(activo, ct);

        return causas.Select(AMapear).ToList();
    }

    public async Task<CausaMovimientoDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var causa = await ObtenerCausaAsync(id, ct);

        return AMapear(causa);
    }

    public async Task<CausaMovimientoDto> CrearAsync(
        CrearCausaMovimientoDto solicitud, CancellationToken ct = default)
    {
        var descripcion = CausaMovimiento.NormalizarDescripcion(solicitud.Descripcion);

        if (await _repositorio.ExisteDescripcionAsync(descripcion, null, ct))
        {
            throw new ConflictoException(
                $"Ya existe una causa con la descripción '{descripcion}'.");
        }

        var causa = CausaMovimiento.Crear(descripcion);

        await _repositorio.AgregarAsync(causa, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(causa);
    }

    public async Task<CausaMovimientoDto> EditarAsync(
        int id, EditarCausaMovimientoDto solicitud, CancellationToken ct = default)
    {
        var causa = await ObtenerCausaAsync(id, ct);
        var descripcion = CausaMovimiento.NormalizarDescripcion(solicitud.Descripcion);

        if (await _repositorio.ExisteDescripcionAsync(descripcion, id, ct))
        {
            throw new ConflictoException(
                $"Ya existe una causa con la descripción '{descripcion}'.");
        }

        causa.Editar(descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(causa);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var causa = await ObtenerCausaAsync(id, ct);
        causa.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var causa = await ObtenerCausaAsync(id, ct);
        causa.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<CausaMovimiento> ObtenerCausaAsync(int id, CancellationToken ct)
    {
        var causa = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (causa is null)
        {
            throw new NoEncontradoException($"No se encontró la causa con id {id}.");
        }

        return causa;
    }

    private static CausaMovimientoDto AMapear(CausaMovimiento causa)
    {
        return new CausaMovimientoDto(causa.Id, causa.Descripcion, causa.Activo);
    }
}
