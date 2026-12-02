using Optica.Application.Common.Exceptions;
using Optica.Application.MotivosAnulacionVenta.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.MotivosAnulacionVenta;

public class MotivoAnulacionVentaService
{
    private readonly IMotivoAnulacionVentaRepository _repositorio;

    public MotivoAnulacionVentaService(IMotivoAnulacionVentaRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<MotivoAnulacionVentaDto>> ListarAsync(
        bool? activo, CancellationToken ct = default)
    {
        var motivos = await _repositorio.ListarAsync(activo, ct);

        return motivos.Select(AMapear).ToList();
    }

    public async Task<MotivoAnulacionVentaDto> ObtenerAsync(
        int id, CancellationToken ct = default)
    {
        var motivo = await ObtenerMotivoAsync(id, ct);

        return AMapear(motivo);
    }

    public async Task<MotivoAnulacionVentaDto> CrearAsync(
        CrearMotivoAnulacionVentaDto solicitud, CancellationToken ct = default)
    {
        var nombre = MotivoAnulacionVenta.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException(
                $"Ya existe un motivo de anulación con el nombre '{nombre}'.");
        }

        var motivo = MotivoAnulacionVenta.Crear(nombre, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(motivo, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(motivo);
    }

    public async Task<MotivoAnulacionVentaDto> EditarAsync(
        int id, EditarMotivoAnulacionVentaDto solicitud, CancellationToken ct = default)
    {
        var motivo = await ObtenerMotivoAsync(id, ct);
        var nombre = MotivoAnulacionVenta.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException(
                $"Ya existe un motivo de anulación con el nombre '{nombre}'.");
        }

        motivo.Editar(nombre);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(motivo);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var motivo = await ObtenerMotivoAsync(id, ct);
        motivo.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var motivo = await ObtenerMotivoAsync(id, ct);
        motivo.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<MotivoAnulacionVenta> ObtenerMotivoAsync(
        int id, CancellationToken ct)
    {
        var motivo = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (motivo is null)
        {
            throw new NoEncontradoException(
                $"No se encontró el motivo de anulación con id {id}.");
        }

        return motivo;
    }

    private static MotivoAnulacionVentaDto AMapear(MotivoAnulacionVenta motivo)
    {
        return new MotivoAnulacionVentaDto(
            motivo.Id, motivo.Nombre, motivo.Activo, motivo.FechaCreacion);
    }
}
