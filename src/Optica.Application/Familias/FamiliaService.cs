using Optica.Application.Common.Exceptions;
using Optica.Application.Familias.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.Familias;

public class FamiliaService
{
    private readonly IFamiliaRepository _repositorio;

    public FamiliaService(IFamiliaRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<FamiliaDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var familias = await _repositorio.ListarAsync(activo, ct);

        return familias.Select(AMapear).ToList();
    }

    public async Task<FamiliaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var familia = await ObtenerFamiliaAsync(id, ct);

        return AMapear(familia);
    }

    public async Task<FamiliaDto> CrearAsync(CrearFamiliaDto solicitud, CancellationToken ct = default)
    {
        var nombre = Familia.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe una familia con el nombre '{nombre}'.");
        }

        var familia = Familia.Crear(nombre, solicitud.Descripcion, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(familia, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(familia);
    }

    public async Task<FamiliaDto> EditarAsync(int id, ActualizarFamiliaDto solicitud, CancellationToken ct = default)
    {
        var familia = await ObtenerFamiliaAsync(id, ct);
        var nombre = Familia.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe una familia con el nombre '{nombre}'.");
        }

        familia.Editar(nombre, solicitud.Descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(familia);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var familia = await ObtenerFamiliaAsync(id, ct);
        familia.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var familia = await ObtenerFamiliaAsync(id, ct);
        familia.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<Familia> ObtenerFamiliaAsync(int id, CancellationToken ct)
    {
        var familia = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (familia is null)
        {
            throw new NoEncontradoException($"No se encontró la familia con id {id}.");
        }

        return familia;
    }

    private static FamiliaDto AMapear(Familia familia)
    {
        return new FamiliaDto(
            familia.Id,
            familia.Nombre,
            familia.Descripcion,
            familia.Activo,
            familia.FechaCreacion);
    }
}
