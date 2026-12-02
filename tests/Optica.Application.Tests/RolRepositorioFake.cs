using Optica.Application.Common.Exceptions;
using Optica.Application.Roles;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class RolRepositorioFake : IRolRepository
{
    private readonly List<Rol> _roles = new();
    private int _siguienteId = 1;

    public IReadOnlyList<Rol> Todos => _roles;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(Rol rol)
    {
        if (rol.Id == 0)
        {
            rol.AsignarId(_siguienteId++);
        }

        _roles.Add(rol);
    }

    public Task<IReadOnlyList<Rol>> ListarAsync(int organizacionId, CancellationToken ct = default)
    {
        IReadOnlyList<Rol> resultado = _roles.Where(r => r.OrganizacionId == organizacionId).ToList();
        return Task.FromResult(resultado);
    }

    public Task<Rol?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(_roles.FirstOrDefault(r => r.Id == id && r.OrganizacionId == organizacionId));
    }

    public Task<bool> ExisteNombreAsync(
        int organizacionId, string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _roles.Any(r =>
            r.OrganizacionId == organizacionId &&
            r.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || r.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(Rol rol, CancellationToken ct = default)
    {
        rol.AsignarId(_siguienteId++);
        _roles.Add(rol);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe un rol con el mismo nombre en la organización.");
        }

        return Task.CompletedTask;
    }
}
