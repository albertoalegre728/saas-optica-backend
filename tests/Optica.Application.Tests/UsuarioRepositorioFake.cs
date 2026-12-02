using Optica.Application.Common.Exceptions;
using Optica.Application.Usuarios;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class UsuarioRepositorioFake : IUsuarioRepository
{
    private readonly List<Usuario> _usuarios = new();
    private int _siguienteId = 1;

    public IReadOnlyList<Usuario> Todos => _usuarios;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(Usuario usuario)
    {
        if (usuario.Id == 0)
        {
            usuario.AsignarId(_siguienteId++);
        }

        _usuarios.Add(usuario);
    }

    public Task<IReadOnlyList<Usuario>> ListarAsync(int organizacionId, bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<Usuario> resultado = _usuarios
            .Where(u => u.OrganizacionId == organizacionId)
            .Where(u => activo is null || u.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<Usuario?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(
            _usuarios.FirstOrDefault(u => u.Id == id && u.OrganizacionId == organizacionId));
    }

    public Task<Usuario?> ObtenerPorUsernameAsync(string username, CancellationToken ct = default)
    {
        var normalizado = username.Trim().ToLowerInvariant();

        return Task.FromResult(
            _usuarios.FirstOrDefault(u => u.Username.ToLowerInvariant() == normalizado));
    }

    public Task<bool> ExisteUsernameAsync(
        string username, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = username.Trim().ToLowerInvariant();
        var existe = _usuarios.Any(u =>
            u.Username.ToLowerInvariant() == normalizado &&
            (excluirId is null || u.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task<bool> ExisteEmailAsync(
        int organizacionId, string email, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = email.Trim().ToLowerInvariant();
        var existe = _usuarios.Any(u =>
            u.OrganizacionId == organizacionId &&
            u.Email.ToLowerInvariant() == normalizado &&
            (excluirId is null || u.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
    {
        usuario.AsignarId(_siguienteId++);
        _usuarios.Add(usuario);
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
