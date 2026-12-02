using Optica.Application.Common.Exceptions;
using Optica.Application.UsuarioTiendas;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class UsuarioTiendaRepositorioFake : IUsuarioTiendaRepository
{
    private readonly List<UsuarioTienda> _asignaciones = new();
    private int _siguienteId = 1;

    public IReadOnlyList<UsuarioTienda> Todos => _asignaciones;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(UsuarioTienda asignacion)
    {
        if (asignacion.Id == 0)
        {
            asignacion.AsignarId(_siguienteId++);
        }

        _asignaciones.Add(asignacion);
    }

    public Task<UsuarioTienda?> ObtenerAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct = default)
    {
        return Task.FromResult(_asignaciones.FirstOrDefault(a =>
            a.OrganizacionId == organizacionId &&
            a.UsuarioId == usuarioId &&
            a.TiendaId == tiendaId));
    }

    public Task<bool> ExisteAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct = default)
    {
        return Task.FromResult(_asignaciones.Any(a =>
            a.OrganizacionId == organizacionId &&
            a.UsuarioId == usuarioId &&
            a.TiendaId == tiendaId));
    }

    public Task<IReadOnlyList<UsuarioTienda>> ListarPorUsuarioAsync(
        int organizacionId, int usuarioId, CancellationToken ct = default)
    {
        IReadOnlyList<UsuarioTienda> resultado = _asignaciones
            .Where(a => a.OrganizacionId == organizacionId && a.UsuarioId == usuarioId)
            .OrderBy(a => a.TiendaId)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task AgregarAsync(UsuarioTienda asignacion, CancellationToken ct = default)
    {
        asignacion.AsignarId(_siguienteId++);
        _asignaciones.Add(asignacion);
        return Task.CompletedTask;
    }

    public Task EliminarAsync(UsuarioTienda asignacion, CancellationToken ct = default)
    {
        _asignaciones.Remove(asignacion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("El usuario ya tiene asignada esa tienda.");
        }

        return Task.CompletedTask;
    }
}
