using Optica.Application.Common.Exceptions;
using Optica.Application.Tiendas;
using Optica.Application.Trabajadores;
using Optica.Application.TrabajadorTiendas.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.TrabajadorTiendas;

public class TrabajadorTiendaService
{
    private readonly ITrabajadorTiendaRepository _asignaciones;
    private readonly ITrabajadorRepository _trabajadores;
    private readonly ITiendaRepository _tiendas;

    public TrabajadorTiendaService(
        ITrabajadorTiendaRepository asignaciones,
        ITrabajadorRepository trabajadores,
        ITiendaRepository tiendas)
    {
        _asignaciones = asignaciones;
        _trabajadores = trabajadores;
        _tiendas = tiendas;
    }

    public async Task<TrabajadorTiendaDto> AsignarAsync(
        int organizacionId, int trabajadorId, int tiendaId, DateOnly? fechaInicio, CancellationToken ct = default)
    {
        var trabajador = await _trabajadores.ObtenerPorIdAsync(organizacionId, trabajadorId, ct);

        if (trabajador is null)
        {
            throw new NoEncontradoException($"No se encontró el trabajador con id {trabajadorId}.");
        }

        var tienda = await _tiendas.ObtenerPorIdAsync(organizacionId, tiendaId, ct);

        if (tienda is null)
        {
            throw new NoEncontradoException($"No se encontró la tienda con id {tiendaId}.");
        }

        if (!trabajador.Activo)
        {
            throw new ReglaDeDominioException("No se puede asignar una tienda a un trabajador inactivo.");
        }

        if (!tienda.Activo)
        {
            throw new ReglaDeDominioException("No se puede asignar un trabajador a una tienda inactiva.");
        }

        if (await _asignaciones.ExisteActivaAsync(organizacionId, trabajadorId, tiendaId, null, ct))
        {
            throw new ConflictoException("El trabajador ya tiene una asignación activa hacia esa tienda.");
        }

        var asignacion = TrabajadorTienda.Crear(
            organizacionId,
            trabajadorId,
            tiendaId,
            fechaInicio ?? DateOnly.FromDateTime(DateTime.UtcNow),
            DateTimeOffset.UtcNow);

        await _asignaciones.AgregarAsync(asignacion, ct);
        await _asignaciones.GuardarCambiosAsync(ct);

        return AMapear(asignacion);
    }

    public async Task<IReadOnlyList<TrabajadorTiendaDto>> ListarTiendasDeTrabajadorAsync(
        int organizacionId, int trabajadorId, bool incluirHistoricos, CancellationToken ct = default)
    {
        var trabajador = await _trabajadores.ObtenerPorIdAsync(organizacionId, trabajadorId, ct);

        if (trabajador is null)
        {
            throw new NoEncontradoException($"No se encontró el trabajador con id {trabajadorId}.");
        }

        var asignaciones = await _asignaciones.ListarPorTrabajadorAsync(organizacionId, trabajadorId, incluirHistoricos, ct);

        return asignaciones.Select(AMapear).ToList();
    }

    public async Task<IReadOnlyList<TrabajadorTiendaDto>> ListarTrabajadoresDeTiendaAsync(
        int organizacionId, int tiendaId, bool incluirHistoricos, CancellationToken ct = default)
    {
        var tienda = await _tiendas.ObtenerPorIdAsync(organizacionId, tiendaId, ct);

        if (tienda is null)
        {
            throw new NoEncontradoException($"No se encontró la tienda con id {tiendaId}.");
        }

        var asignaciones = await _asignaciones.ListarPorTiendaAsync(organizacionId, tiendaId, incluirHistoricos, ct);

        return asignaciones.Select(AMapear).ToList();
    }

    public async Task FinalizarAsync(int organizacionId, int id, DateOnly? fechaFin, CancellationToken ct = default)
    {
        var asignacion = await ObtenerAsignacionAsync(organizacionId, id, ct);
        asignacion.Finalizar(fechaFin ?? DateOnly.FromDateTime(DateTime.UtcNow));
        await _asignaciones.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var asignacion = await ObtenerAsignacionAsync(organizacionId, id, ct);

        var trabajador = await _trabajadores.ObtenerPorIdAsync(organizacionId, asignacion.TrabajadorId, ct)
            ?? throw new NoEncontradoException($"No se encontró el trabajador con id {asignacion.TrabajadorId}.");

        var tienda = await _tiendas.ObtenerPorIdAsync(organizacionId, asignacion.TiendaId, ct)
            ?? throw new NoEncontradoException($"No se encontró la tienda con id {asignacion.TiendaId}.");

        if (!trabajador.Activo)
        {
            throw new ReglaDeDominioException("No se puede reactivar la asignación: el trabajador está inactivo.");
        }

        if (!tienda.Activo)
        {
            throw new ReglaDeDominioException("No se puede reactivar la asignación: la tienda está inactiva.");
        }

        if (await _asignaciones.ExisteActivaAsync(organizacionId, asignacion.TrabajadorId, asignacion.TiendaId, asignacion.Id, ct))
        {
            throw new ConflictoException("Ya existe otra asignación activa del trabajador hacia esa tienda.");
        }

        asignacion.Reactivar();
        await _asignaciones.GuardarCambiosAsync(ct);
    }

    private async Task<TrabajadorTienda> ObtenerAsignacionAsync(int organizacionId, int id, CancellationToken ct)
    {
        var asignacion = await _asignaciones.ObtenerPorIdAsync(organizacionId, id, ct);

        if (asignacion is null)
        {
            throw new NoEncontradoException($"No se encontró la asignación con id {id}.");
        }

        return asignacion;
    }

    private static TrabajadorTiendaDto AMapear(TrabajadorTienda asignacion)
    {
        return new TrabajadorTiendaDto(
            asignacion.Id,
            asignacion.TrabajadorId,
            asignacion.TiendaId,
            asignacion.FechaInicio,
            asignacion.FechaFin,
            asignacion.Activo,
            asignacion.FechaCreacion);
    }
}
