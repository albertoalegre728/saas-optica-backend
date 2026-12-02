using Optica.Application.Common.Exceptions;
using Optica.Application.MaterialesLuna.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.MaterialesLuna;

public class MaterialLunaService
{
    private readonly IMaterialLunaRepository _repositorio;

    public MaterialLunaService(IMaterialLunaRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<MaterialLunaDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var materiales = await _repositorio.ListarAsync(activo, ct);

        return materiales.Select(AMapear).ToList();
    }

    public async Task<MaterialLunaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var material = await ObtenerMaterialAsync(id, ct);

        return AMapear(material);
    }

    public async Task<MaterialLunaDto> CrearAsync(CrearMaterialLunaDto solicitud, CancellationToken ct = default)
    {
        var nombre = MaterialLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe un material con el nombre '{nombre}'.");
        }

        var material = MaterialLuna.Crear(nombre, solicitud.Descripcion, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(material, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(material);
    }

    public async Task<MaterialLunaDto> EditarAsync(
        int id, ActualizarMaterialLunaDto solicitud, CancellationToken ct = default)
    {
        var material = await ObtenerMaterialAsync(id, ct);
        var nombre = MaterialLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe un material con el nombre '{nombre}'.");
        }

        material.Editar(nombre, solicitud.Descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(material);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var material = await ObtenerMaterialAsync(id, ct);
        material.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var material = await ObtenerMaterialAsync(id, ct);
        material.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<MaterialLuna> ObtenerMaterialAsync(int id, CancellationToken ct)
    {
        var material = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (material is null)
        {
            throw new NoEncontradoException($"No se encontró el material con id {id}.");
        }

        return material;
    }

    private static MaterialLunaDto AMapear(MaterialLuna material)
    {
        return new MaterialLunaDto(
            material.Id,
            material.Nombre,
            material.Descripcion,
            material.Activo,
            material.FechaCreacion);
    }
}
