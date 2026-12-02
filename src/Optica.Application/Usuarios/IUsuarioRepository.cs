using Optica.Domain.Entities;

namespace Optica.Application.Usuarios;

public interface IUsuarioRepository
{
    Task<IReadOnlyList<Usuario>> ListarAsync(int organizacionId, bool? activo, CancellationToken ct = default);

    Task<Usuario?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default);

    Task<Usuario?> ObtenerPorUsernameAsync(string username, CancellationToken ct = default);

    Task<bool> ExisteUsernameAsync(
        string username, int? excluirId = null, CancellationToken ct = default);

    Task<bool> ExisteEmailAsync(
        int organizacionId, string email, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(Usuario usuario, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
