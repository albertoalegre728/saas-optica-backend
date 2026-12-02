using Optica.Application.Common.Exceptions;
using Optica.Application.TratamientosLuna.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.TratamientosLuna;

public class TratamientoLunaService
{
    private readonly ITratamientoLunaRepository _repositorio;

    public TratamientoLunaService(ITratamientoLunaRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<TratamientoLunaDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var tratamientos = await _repositorio.ListarAsync(activo, ct);

        return tratamientos.Select(AMapear).ToList();
    }

    public async Task<TratamientoLunaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var tratamiento = await ObtenerTratamientoAsync(id, ct);

        return AMapear(tratamiento);
    }

    public async Task<TratamientoLunaDto> CrearAsync(CrearTratamientoLunaDto solicitud, CancellationToken ct = default)
    {
        var nombre = TratamientoLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe un tratamiento con el nombre '{nombre}'.");
        }

        var tratamiento = TratamientoLuna.Crear(nombre, solicitud.Descripcion, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(tratamiento, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(tratamiento);
    }

    public async Task<TratamientoLunaDto> EditarAsync(
        int id, ActualizarTratamientoLunaDto solicitud, CancellationToken ct = default)
    {
        var tratamiento = await ObtenerTratamientoAsync(id, ct);
        var nombre = TratamientoLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe un tratamiento con el nombre '{nombre}'.");
        }

        tratamiento.Editar(nombre, solicitud.Descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(tratamiento);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var tratamiento = await ObtenerTratamientoAsync(id, ct);
        tratamiento.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var tratamiento = await ObtenerTratamientoAsync(id, ct);
        tratamiento.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<TratamientoLuna> ObtenerTratamientoAsync(int id, CancellationToken ct)
    {
        var tratamiento = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (tratamiento is null)
        {
            throw new NoEncontradoException($"No se encontró el tratamiento con id {id}.");
        }

        return tratamiento;
    }

    private static TratamientoLunaDto AMapear(TratamientoLuna tratamiento)
    {
        return new TratamientoLunaDto(
            tratamiento.Id,
            tratamiento.Nombre,
            tratamiento.Descripcion,
            tratamiento.Activo,
            tratamiento.FechaCreacion);
    }
}
