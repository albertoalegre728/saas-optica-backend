using Optica.Application.Common.Exceptions;
using Optica.Application.MediosPago.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.MediosPago;

public class MedioPagoService
{
    private readonly IMedioPagoRepository _repositorio;

    public MedioPagoService(IMedioPagoRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<MedioPagoDto>> ListarAsync(
        bool? activo, CancellationToken ct = default)
    {
        var medios = await _repositorio.ListarAsync(activo, ct);

        return medios.Select(AMapear).ToList();
    }

    public async Task<MedioPagoDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var medio = await ObtenerMedioAsync(id, ct);

        return AMapear(medio);
    }

    public async Task<MedioPagoDto> CrearAsync(
        CrearMedioPagoDto solicitud, CancellationToken ct = default)
    {
        var nombre = MedioPago.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException(
                $"Ya existe un medio de pago con el nombre '{nombre}'.");
        }

        var medio = MedioPago.Crear(nombre, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(medio, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(medio);
    }

    public async Task<MedioPagoDto> EditarAsync(
        int id, EditarMedioPagoDto solicitud, CancellationToken ct = default)
    {
        var medio = await ObtenerMedioAsync(id, ct);
        var nombre = MedioPago.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException(
                $"Ya existe un medio de pago con el nombre '{nombre}'.");
        }

        medio.Editar(nombre);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(medio);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var medio = await ObtenerMedioAsync(id, ct);
        medio.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var medio = await ObtenerMedioAsync(id, ct);
        medio.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<MedioPago> ObtenerMedioAsync(int id, CancellationToken ct)
    {
        var medio = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (medio is null)
        {
            throw new NoEncontradoException(
                $"No se encontró el medio de pago con id {id}.");
        }

        return medio;
    }

    private static MedioPagoDto AMapear(MedioPago medio)
    {
        return new MedioPagoDto(
            medio.Id, medio.Nombre, medio.Activo, medio.FechaCreacion);
    }
}
