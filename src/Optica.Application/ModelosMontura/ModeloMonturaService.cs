using Optica.Application.Common.Exceptions;
using Optica.Application.MarcasMontura;
using Optica.Application.ModelosMontura.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.ModelosMontura;

public class ModeloMonturaService
{
    private readonly IModeloMonturaRepository _repositorio;
    private readonly IMarcaMonturaRepository _marcas;

    public ModeloMonturaService(
        IModeloMonturaRepository repositorio,
        IMarcaMonturaRepository marcas)
    {
        _repositorio = repositorio;
        _marcas = marcas;
    }

    public async Task<IReadOnlyList<ModeloMonturaDto>> ListarAsync(
        bool? activo, int? marcaId, CancellationToken ct = default)
    {
        var modelos = await _repositorio.ListarAsync(activo, marcaId, ct);

        return modelos.Select(AMapear).ToList();
    }

    public async Task<ModeloMonturaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var modelo = await ObtenerModeloAsync(id, ct);

        return AMapear(modelo);
    }

    public async Task<ModeloMonturaDto> CrearAsync(CrearModeloMonturaDto solicitud, CancellationToken ct = default)
    {
        var nombre = ModeloMontura.NormalizarNombre(solicitud.Nombre);
        await AsegurarMarcaActivaAsync(solicitud.MarcaId, ct);

        if (await _repositorio.ExisteNombreEnMarcaAsync(nombre, solicitud.MarcaId, null, ct))
        {
            throw new ConflictoException($"Ya existe un modelo con el nombre '{nombre}' en la marca indicada.");
        }

        var modelo = ModeloMontura.Crear(nombre, solicitud.MarcaId, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(modelo, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(modelo);
    }

    public async Task<ModeloMonturaDto> EditarAsync(
        int id, ActualizarModeloMonturaDto solicitud, CancellationToken ct = default)
    {
        var modelo = await ObtenerModeloAsync(id, ct);
        var nombre = ModeloMontura.NormalizarNombre(solicitud.Nombre);
        await AsegurarMarcaActivaAsync(solicitud.MarcaId, ct);

        if (await _repositorio.ExisteNombreEnMarcaAsync(nombre, solicitud.MarcaId, id, ct))
        {
            throw new ConflictoException($"Ya existe un modelo con el nombre '{nombre}' en la marca indicada.");
        }

        modelo.Editar(nombre, solicitud.MarcaId);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(modelo);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var modelo = await ObtenerModeloAsync(id, ct);
        modelo.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var modelo = await ObtenerModeloAsync(id, ct);
        await AsegurarMarcaActivaAsync(modelo.MarcaId, ct);
        modelo.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task AsegurarMarcaActivaAsync(int marcaId, CancellationToken ct)
    {
        var marca = await _marcas.ObtenerPorIdAsync(marcaId, ct);

        if (marca is null)
        {
            throw new NoEncontradoException($"No se encontró la marca con id {marcaId}.");
        }

        if (!marca.Activo)
        {
            throw new ConflictoException($"La marca con id {marcaId} está inactiva.");
        }
    }

    private async Task<ModeloMontura> ObtenerModeloAsync(int id, CancellationToken ct)
    {
        var modelo = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (modelo is null)
        {
            throw new NoEncontradoException($"No se encontró el modelo con id {id}.");
        }

        return modelo;
    }

    private static ModeloMonturaDto AMapear(ModeloMontura modelo)
    {
        return new ModeloMonturaDto(
            modelo.Id,
            modelo.Nombre,
            modelo.MarcaId,
            modelo.Activo,
            modelo.FechaCreacion);
    }
}
