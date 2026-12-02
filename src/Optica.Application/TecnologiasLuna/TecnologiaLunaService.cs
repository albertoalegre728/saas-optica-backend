using Optica.Application.Common.Exceptions;
using Optica.Application.TecnologiasLuna.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.TecnologiasLuna;

public class TecnologiaLunaService
{
    private readonly ITecnologiaLunaRepository _repositorio;

    public TecnologiaLunaService(ITecnologiaLunaRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<TecnologiaLunaDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var tecnologias = await _repositorio.ListarAsync(activo, ct);

        return tecnologias.Select(AMapear).ToList();
    }

    public async Task<TecnologiaLunaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var tecnologia = await ObtenerTecnologiaAsync(id, ct);

        return AMapear(tecnologia);
    }

    public async Task<TecnologiaLunaDto> CrearAsync(CrearTecnologiaLunaDto solicitud, CancellationToken ct = default)
    {
        var nombre = TecnologiaLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
        {
            throw new ConflictoException($"Ya existe una tecnología con el nombre '{nombre}'.");
        }

        var tecnologia = TecnologiaLuna.Crear(nombre, solicitud.Descripcion, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(tecnologia, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(tecnologia);
    }

    public async Task<TecnologiaLunaDto> EditarAsync(
        int id, ActualizarTecnologiaLunaDto solicitud, CancellationToken ct = default)
    {
        var tecnologia = await ObtenerTecnologiaAsync(id, ct);
        var nombre = TecnologiaLuna.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(nombre, id, ct))
        {
            throw new ConflictoException($"Ya existe una tecnología con el nombre '{nombre}'.");
        }

        tecnologia.Editar(nombre, solicitud.Descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(tecnologia);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var tecnologia = await ObtenerTecnologiaAsync(id, ct);
        tecnologia.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var tecnologia = await ObtenerTecnologiaAsync(id, ct);
        tecnologia.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<TecnologiaLuna> ObtenerTecnologiaAsync(int id, CancellationToken ct)
    {
        var tecnologia = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (tecnologia is null)
        {
            throw new NoEncontradoException($"No se encontró la tecnología con id {id}.");
        }

        return tecnologia;
    }

    private static TecnologiaLunaDto AMapear(TecnologiaLuna tecnologia)
    {
        return new TecnologiaLunaDto(
            tecnologia.Id,
            tecnologia.Nombre,
            tecnologia.Descripcion,
            tecnologia.Activo,
            tecnologia.FechaCreacion);
    }
}
