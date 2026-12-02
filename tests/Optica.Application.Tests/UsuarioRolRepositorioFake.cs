using Optica.Application.UsuarioRoles;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class UsuarioRolRepositorioFake : IUsuarioRolRepository
{
    private readonly List<UsuarioRol> _asignaciones = new();
    private int _siguienteId = 1;

    public IReadOnlyList<UsuarioRol> Todos => _asignaciones;

    public void Sembrar(UsuarioRol asignacion)
    {
        if (asignacion.Id == 0)
        {
            asignacion.AsignarId(_siguienteId++);
        }

        _asignaciones.Add(asignacion);
    }

    public Task<UsuarioRol?> ObtenerAsync(
        int organizacionId, int usuarioId, int rolId, CancellationToken ct = default)
    {
        return Task.FromResult(_asignaciones.FirstOrDefault(a =>
            a.OrganizacionId == organizacionId && a.UsuarioId == usuarioId && a.RolId == rolId));
    }

    public Task<bool> ExisteAsync(
        int organizacionId, int usuarioId, int rolId, CancellationToken ct = default)
    {
        return Task.FromResult(_asignaciones.Any(a =>
            a.OrganizacionId == organizacionId && a.UsuarioId == usuarioId && a.RolId == rolId));
    }

    public Task<IReadOnlyList<UsuarioRol>> ListarPorUsuarioAsync(
        int organizacionId, int usuarioId, CancellationToken ct = default)
    {
        IReadOnlyList<UsuarioRol> resultado = _asignaciones
            .Where(a => a.OrganizacionId == organizacionId && a.UsuarioId == usuarioId)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<IReadOnlyList<UsuarioRol>> ListarPorRolAsync(
        int organizacionId, int rolId, CancellationToken ct = default)
    {
        IReadOnlyList<UsuarioRol> resultado = _asignaciones
            .Where(a => a.OrganizacionId == organizacionId && a.RolId == rolId)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task AgregarAsync(UsuarioRol asignacion, CancellationToken ct = default)
    {
        asignacion.AsignarId(_siguienteId++);
        _asignaciones.Add(asignacion);
        return Task.CompletedTask;
    }

    public Task EliminarAsync(UsuarioRol asignacion, CancellationToken ct = default)
    {
        _asignaciones.Remove(asignacion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
