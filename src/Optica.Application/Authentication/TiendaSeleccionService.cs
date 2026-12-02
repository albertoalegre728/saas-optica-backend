using Optica.Application.Common.Exceptions;
using Optica.Application.Tiendas;
using Optica.Application.UsuarioTiendas;
using Optica.Domain.Entities;

namespace Optica.Application.Authentication;

public class TiendaSeleccionService
{
    private readonly IUsuarioTiendaRepository _asignaciones;
    private readonly ITiendaRepository _tiendas;

    public TiendaSeleccionService(
        IUsuarioTiendaRepository asignaciones,
        ITiendaRepository tiendas)
    {
        _asignaciones = asignaciones;
        _tiendas = tiendas;
    }

    public async Task<Tienda> ObtenerTiendaPorDefectoAsync(
        int organizacionId, int usuarioId, CancellationToken ct = default)
    {
        var asignaciones = await _asignaciones.ListarPorUsuarioAsync(organizacionId, usuarioId, ct);

        foreach (var asignacion in asignaciones.OrderBy(a => a.TiendaId))
        {
            var tienda = await _tiendas.ObtenerPorIdAsync(organizacionId, asignacion.TiendaId, ct);

            if (tienda is not null && tienda.Activo)
            {
                return tienda;
            }
        }

        throw new SinTiendaAsignadaException("El usuario no tiene tiendas activas asignadas.");
    }

    public async Task<IReadOnlyList<Tienda>> ListarDisponiblesAsync(
        int organizacionId, int usuarioId, CancellationToken ct = default)
    {
        var asignaciones = await _asignaciones.ListarPorUsuarioAsync(organizacionId, usuarioId, ct);
        var tiendas = new List<Tienda>();

        foreach (var asignacion in asignaciones.OrderBy(a => a.TiendaId))
        {
            var tienda = await _tiendas.ObtenerPorIdAsync(organizacionId, asignacion.TiendaId, ct);

            if (tienda is not null && tienda.Activo)
            {
                tiendas.Add(tienda);
            }
        }

        return tiendas;
    }

    public async Task<bool> EstaAsignadaAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct = default)
    {
        var tienda = await _tiendas.ObtenerPorIdAsync(organizacionId, tiendaId, ct);

        if (tienda is null || !tienda.Activo)
        {
            return false;
        }

        return await _asignaciones.ExisteAsync(organizacionId, usuarioId, tiendaId, ct);
    }
}
