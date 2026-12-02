using Optica.Application.Common.Exceptions;
using Optica.Application.DisenosLuna.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.DisenosLuna;

public class DisenoLunaService
{
    private readonly IDisenoLunaRepository _repositorio;

    public DisenoLunaService(IDisenoLunaRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<DisenoLunaDto>> ListarAsync(CancellationToken ct = default)
    {
        var disenos = await _repositorio.ListarAsync(ct);

        return disenos.Select(AMapear).ToList();
    }

    public async Task<DisenoLunaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var diseno = await ObtenerDisenoAsync(id, ct);

        return AMapear(diseno);
    }

    public async Task<DisenoLunaDto> CrearAsync(CrearDisenoLunaDto solicitud, CancellationToken ct = default)
    {
        var nombre = DisenoLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe un diseño de luna con el nombre '{nombre}'.");
        }

        var diseno = DisenoLuna.Crear(nombre, solicitud.Descripcion);

        await _repositorio.AgregarAsync(diseno, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(diseno);
    }

    public async Task<DisenoLunaDto> EditarAsync(
        int id, ActualizarDisenoLunaDto solicitud, CancellationToken ct = default)
    {
        var diseno = await ObtenerDisenoAsync(id, ct);
        var nombre = DisenoLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe un diseño de luna con el nombre '{nombre}'.");
        }

        diseno.Editar(nombre, solicitud.Descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(diseno);
    }

    private async Task<DisenoLuna> ObtenerDisenoAsync(int id, CancellationToken ct)
    {
        var diseno = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (diseno is null)
        {
            throw new NoEncontradoException($"No se encontró el diseño de luna con id {id}.");
        }

        return diseno;
    }

    private static DisenoLunaDto AMapear(DisenoLuna diseno)
    {
        return new DisenoLunaDto(diseno.Id, diseno.Nombre, diseno.Descripcion);
    }
}
