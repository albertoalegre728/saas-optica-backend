using Optica.Application.Common.Exceptions;
using Optica.Application.Ocupaciones.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.Ocupaciones;

public class OcupacionService
{
    private readonly IOcupacionRepository _repositorio;

    public OcupacionService(IOcupacionRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<OcupacionDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var ocupaciones = await _repositorio.ListarAsync(activo, ct);

        return ocupaciones.Select(AMapear).ToList();
    }

    public async Task<OcupacionDto> CrearAsync(CrearOcupacionDto solicitud, CancellationToken ct = default)
    {
        var nombre = Ocupacion.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe una ocupación con el nombre '{nombre}'.");
        }

        var ocupacion = Ocupacion.Crear(nombre);
        await _repositorio.AgregarAsync(ocupacion, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(ocupacion);
    }

    public async Task<OcupacionDto> EditarAsync(int id, EditarOcupacionDto solicitud, CancellationToken ct = default)
    {
        var ocupacion = await ObtenerOcupacionAsync(id, ct);
        var nombre = Ocupacion.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe una ocupación con el nombre '{nombre}'.");
        }

        ocupacion.CambiarNombre(nombre);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(ocupacion);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var ocupacion = await ObtenerOcupacionAsync(id, ct);
        ocupacion.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var ocupacion = await ObtenerOcupacionAsync(id, ct);

        if (await _repositorio.ExisteNombreAsync(ocupacion.Nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe una ocupación con el nombre '{ocupacion.Nombre}'.");
        }

        ocupacion.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<Ocupacion> ObtenerOcupacionAsync(int id, CancellationToken ct)
    {
        var ocupacion = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (ocupacion is null)
        {
            throw new NoEncontradoException($"No se encontró la ocupación con id {id}.");
        }

        return ocupacion;
    }

    private static OcupacionDto AMapear(Ocupacion ocupacion)
    {
        return new OcupacionDto(ocupacion.Id, ocupacion.Nombre, ocupacion.Activo);
    }
}
