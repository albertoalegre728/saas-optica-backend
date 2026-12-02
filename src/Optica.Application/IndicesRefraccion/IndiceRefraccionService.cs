using Optica.Application.Common.Exceptions;
using Optica.Application.IndicesRefraccion.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.IndicesRefraccion;

public class IndiceRefraccionService
{
    private readonly IIndiceRefraccionRepository _repositorio;

    public IndiceRefraccionService(IIndiceRefraccionRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<IndiceRefraccionDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var indices = await _repositorio.ListarAsync(activo, ct);

        return indices.Select(AMapear).ToList();
    }

    public async Task<IndiceRefraccionDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var indice = await ObtenerIndiceAsync(id, ct);

        return AMapear(indice);
    }

    public async Task<IndiceRefraccionDto> CrearAsync(CrearIndiceRefraccionDto solicitud, CancellationToken ct = default)
    {
        var nombre = IndiceRefraccion.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe un índice de refracción con el nombre '{nombre}'.");
        }

        var indice = IndiceRefraccion.Crear(nombre, solicitud.Descripcion, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(indice, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(indice);
    }

    public async Task<IndiceRefraccionDto> EditarAsync(
        int id, ActualizarIndiceRefraccionDto solicitud, CancellationToken ct = default)
    {
        var indice = await ObtenerIndiceAsync(id, ct);
        var nombre = IndiceRefraccion.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe un índice de refracción con el nombre '{nombre}'.");
        }

        indice.Editar(nombre, solicitud.Descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(indice);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var indice = await ObtenerIndiceAsync(id, ct);
        indice.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var indice = await ObtenerIndiceAsync(id, ct);
        indice.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<IndiceRefraccion> ObtenerIndiceAsync(int id, CancellationToken ct)
    {
        var indice = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (indice is null)
        {
            throw new NoEncontradoException($"No se encontró el índice de refracción con id {id}.");
        }

        return indice;
    }

    private static IndiceRefraccionDto AMapear(IndiceRefraccion indice)
    {
        return new IndiceRefraccionDto(
            indice.Id,
            indice.Nombre,
            indice.Descripcion,
            indice.Activo,
            indice.FechaCreacion);
    }
}
