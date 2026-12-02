using Optica.Application.Common.Exceptions;
using Optica.Application.TiposUso.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.TiposUso;

public class TipoUsoService
{
    private readonly ITipoUsoRepository _repositorio;

    public TipoUsoService(ITipoUsoRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<TipoUsoDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var tipos = await _repositorio.ListarAsync(activo, ct);

        return tipos.Select(AMapear).ToList();
    }

    public async Task<TipoUsoDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var tipoUso = await ObtenerTipoUsoAsync(id, ct);

        return AMapear(tipoUso);
    }

    public async Task<TipoUsoDto> CrearAsync(CrearTipoUsoDto solicitud, CancellationToken ct = default)
    {
        var nombre = TipoUso.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe un tipo de uso con el nombre '{nombre}'.");
        }

        var tipoUso = TipoUso.Crear(nombre, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(tipoUso, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(tipoUso);
    }

    public async Task<TipoUsoDto> EditarAsync(int id, ActualizarTipoUsoDto solicitud, CancellationToken ct = default)
    {
        var tipoUso = await ObtenerTipoUsoAsync(id, ct);
        var nombre = TipoUso.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe un tipo de uso con el nombre '{nombre}'.");
        }

        tipoUso.Editar(nombre);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(tipoUso);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var tipoUso = await ObtenerTipoUsoAsync(id, ct);
        tipoUso.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var tipoUso = await ObtenerTipoUsoAsync(id, ct);
        tipoUso.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<TipoUso> ObtenerTipoUsoAsync(int id, CancellationToken ct)
    {
        var tipoUso = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (tipoUso is null)
        {
            throw new NoEncontradoException($"No se encontró el tipo de uso con id {id}.");
        }

        return tipoUso;
    }

    private static TipoUsoDto AMapear(TipoUso tipoUso)
    {
        return new TipoUsoDto(
            tipoUso.Id,
            tipoUso.Nombre,
            tipoUso.Activo,
            tipoUso.FechaCreacion);
    }
}
