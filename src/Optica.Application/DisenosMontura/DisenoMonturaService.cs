using Optica.Application.Common.Exceptions;
using Optica.Application.DisenosMontura.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.DisenosMontura;

public class DisenoMonturaService
{
    private readonly IDisenoMonturaRepository _repositorio;

    public DisenoMonturaService(IDisenoMonturaRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<DisenoMonturaDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var disenos = await _repositorio.ListarAsync(activo, ct);

        return disenos.Select(AMapear).ToList();
    }

    public async Task<DisenoMonturaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var diseno = await ObtenerDisenoAsync(id, ct);

        return AMapear(diseno);
    }

    public async Task<DisenoMonturaDto> CrearAsync(CrearDisenoMonturaDto solicitud, CancellationToken ct = default)
    {
        var descripcion = DisenoMontura.NormalizarDescripcion(solicitud.Descripcion);

        if (await _repositorio.ExisteDescripcionAsync(descripcion, null, ct))
        {
            throw new ConflictoException($"Ya existe un diseño con la descripción '{descripcion}'.");
        }

        var diseno = DisenoMontura.Crear(descripcion, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(diseno, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(diseno);
    }

    public async Task<DisenoMonturaDto> EditarAsync(
        int id, ActualizarDisenoMonturaDto solicitud, CancellationToken ct = default)
    {
        var diseno = await ObtenerDisenoAsync(id, ct);
        var descripcion = DisenoMontura.NormalizarDescripcion(solicitud.Descripcion);

        if (await _repositorio.ExisteDescripcionAsync(descripcion, id, ct))
        {
            throw new ConflictoException($"Ya existe un diseño con la descripción '{descripcion}'.");
        }

        diseno.Editar(descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(diseno);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var diseno = await ObtenerDisenoAsync(id, ct);
        diseno.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var diseno = await ObtenerDisenoAsync(id, ct);
        diseno.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<DisenoMontura> ObtenerDisenoAsync(int id, CancellationToken ct)
    {
        var diseno = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (diseno is null)
        {
            throw new NoEncontradoException($"No se encontró el diseño con id {id}.");
        }

        return diseno;
    }

    private static DisenoMonturaDto AMapear(DisenoMontura diseno)
    {
        return new DisenoMonturaDto(
            diseno.Id,
            diseno.Descripcion,
            diseno.Activo,
            diseno.FechaCreacion);
    }
}
