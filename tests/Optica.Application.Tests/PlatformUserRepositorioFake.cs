using Optica.Application.PlatformUsers;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class PlatformUserRepositorioFake : IPlatformUserRepository
{
    private readonly List<PlatformUser> _usuarios = new();
    private int _siguienteId = 1;

    public IReadOnlyList<PlatformUser> Todos => _usuarios;

    public void Sembrar(PlatformUser usuario)
    {
        if (usuario.Id == 0)
        {
            usuario.AsignarId(_siguienteId++);
        }

        _usuarios.Add(usuario);
    }

    public Task<IReadOnlyList<PlatformUser>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<PlatformUser> resultado = _usuarios
            .Where(u => activo is null || u.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<PlatformUser?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_usuarios.FirstOrDefault(u => u.Id == id));
    }

    public Task<PlatformUser?> ObtenerPorUsernameAsync(string username, CancellationToken ct = default)
    {
        var normalizado = username.Trim().ToLowerInvariant();
        return Task.FromResult(_usuarios.FirstOrDefault(u => u.Username.ToLowerInvariant() == normalizado));
    }

    public Task<bool> ExisteUsernameAsync(string username, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = username.Trim().ToLowerInvariant();
        var existe = _usuarios.Any(u =>
            u.Username.ToLowerInvariant() == normalizado &&
            (excluirId is null || u.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task<bool> ExisteEmailAsync(string email, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = email.Trim().ToLowerInvariant();
        var existe = _usuarios.Any(u =>
            u.Email.ToLowerInvariant() == normalizado &&
            (excluirId is null || u.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(PlatformUser usuario, CancellationToken ct = default)
    {
        usuario.AsignarId(_siguienteId++);
        _usuarios.Add(usuario);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
