using Optica.Application.Common.Exceptions;
using Optica.Application.FocalidadesLuna.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.FocalidadesLuna;

public class FocalidadLunaService
{
    private readonly IFocalidadLunaRepository _repositorio;

    public FocalidadLunaService(IFocalidadLunaRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<FocalidadLunaDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var focalidades = await _repositorio.ListarAsync(activo, ct);

        return focalidades.Select(AMapear).ToList();
    }

    public async Task<FocalidadLunaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var focalidad = await ObtenerFocalidadAsync(id, ct);

        return AMapear(focalidad);
    }

    public async Task<FocalidadLunaDto> CrearAsync(CrearFocalidadLunaDto solicitud, CancellationToken ct = default)
    {
        var nombre = FocalidadLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe una focalidad con el nombre '{nombre}'.");
        }

        var focalidad = FocalidadLuna.Crear(nombre, solicitud.Descripcion, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(focalidad, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(focalidad);
    }

    public async Task<FocalidadLunaDto> EditarAsync(
        int id, ActualizarFocalidadLunaDto solicitud, CancellationToken ct = default)
    {
        var focalidad = await ObtenerFocalidadAsync(id, ct);
        var nombre = FocalidadLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe una focalidad con el nombre '{nombre}'.");
        }

        focalidad.Editar(nombre, solicitud.Descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(focalidad);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var focalidad = await ObtenerFocalidadAsync(id, ct);
        focalidad.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var focalidad = await ObtenerFocalidadAsync(id, ct);
        focalidad.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<FocalidadLuna> ObtenerFocalidadAsync(int id, CancellationToken ct)
    {
        var focalidad = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (focalidad is null)
        {
            throw new NoEncontradoException($"No se encontró la focalidad con id {id}.");
        }

        return focalidad;
    }

    private static FocalidadLunaDto AMapear(FocalidadLuna focalidad)
    {
        return new FocalidadLunaDto(
            focalidad.Id,
            focalidad.Nombre,
            focalidad.Descripcion,
            focalidad.Activo,
            focalidad.FechaCreacion);
    }
}
