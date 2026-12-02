using Optica.Application.Common.Exceptions;
using Optica.Application.MarcasMontura.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.MarcasMontura;

public class MarcaMonturaService
{
    private readonly IMarcaMonturaRepository _repositorio;

    public MarcaMonturaService(IMarcaMonturaRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<MarcaMonturaDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var marcas = await _repositorio.ListarAsync(activo, ct);

        return marcas.Select(AMapear).ToList();
    }

    public async Task<MarcaMonturaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var marca = await ObtenerMarcaAsync(id, ct);

        return AMapear(marca);
    }

    public async Task<MarcaMonturaDto> CrearAsync(CrearMarcaMonturaDto solicitud, CancellationToken ct = default)
    {
        var nombre = MarcaMontura.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe una marca con el nombre '{nombre}'.");
        }

        var marca = MarcaMontura.Crear(nombre, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(marca, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(marca);
    }

    public async Task<MarcaMonturaDto> EditarAsync(
        int id, ActualizarMarcaMonturaDto solicitud, CancellationToken ct = default)
    {
        var marca = await ObtenerMarcaAsync(id, ct);
        var nombre = MarcaMontura.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe una marca con el nombre '{nombre}'.");
        }

        marca.Editar(nombre);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(marca);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var marca = await ObtenerMarcaAsync(id, ct);
        marca.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var marca = await ObtenerMarcaAsync(id, ct);
        marca.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<MarcaMontura> ObtenerMarcaAsync(int id, CancellationToken ct)
    {
        var marca = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (marca is null)
        {
            throw new NoEncontradoException($"No se encontró la marca con id {id}.");
        }

        return marca;
    }

    private static MarcaMonturaDto AMapear(MarcaMontura marca)
    {
        return new MarcaMonturaDto(
            marca.Id,
            marca.Nombre,
            marca.Activo,
            marca.FechaCreacion);
    }
}
