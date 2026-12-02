using Optica.Application.Common.Exceptions;
using Optica.Application.TrabajadorTiendas;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class TrabajadorTiendaRepositorioFake : ITrabajadorTiendaRepository
{
    private readonly List<TrabajadorTienda> _asignaciones = new();
    private int _siguienteId = 1;

    public IReadOnlyList<TrabajadorTienda> Todos => _asignaciones;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(TrabajadorTienda asignacion)
    {
        if (asignacion.Id == 0)
        {
            asignacion.AsignarId(_siguienteId++);
        }

        _asignaciones.Add(asignacion);
    }

    public Task<IReadOnlyList<TrabajadorTienda>> ListarPorTrabajadorAsync(
        int organizacionId, int trabajadorId, bool incluirHistoricos, CancellationToken ct = default)
    {
        IReadOnlyList<TrabajadorTienda> resultado = _asignaciones
            .Where(a => a.OrganizacionId == organizacionId && a.TrabajadorId == trabajadorId)
            .Where(a => incluirHistoricos || a.Activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<IReadOnlyList<TrabajadorTienda>> ListarPorTiendaAsync(
        int organizacionId, int tiendaId, bool incluirHistoricos, CancellationToken ct = default)
    {
        IReadOnlyList<TrabajadorTienda> resultado = _asignaciones
            .Where(a => a.OrganizacionId == organizacionId && a.TiendaId == tiendaId)
            .Where(a => incluirHistoricos || a.Activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<TrabajadorTienda?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(
            _asignaciones.FirstOrDefault(a => a.Id == id && a.OrganizacionId == organizacionId));
    }

    public Task<bool> ExisteActivaAsync(
        int organizacionId, int trabajadorId, int tiendaId, int? excluirId = null, CancellationToken ct = default)
    {
        var existe = _asignaciones.Any(a =>
            a.OrganizacionId == organizacionId &&
            a.TrabajadorId == trabajadorId &&
            a.TiendaId == tiendaId &&
            a.Activo &&
            (excluirId is null || a.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(TrabajadorTienda asignacion, CancellationToken ct = default)
    {
        asignacion.AsignarId(_siguienteId++);
        _asignaciones.Add(asignacion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Conflicto de unicidad.");
        }

        return Task.CompletedTask;
    }
}
