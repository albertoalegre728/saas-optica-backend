using Optica.Domain.Entities;

namespace Optica.Application.PlatformUsers;

public interface IPlatformUserRepository
{
    Task<IReadOnlyList<PlatformUser>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<PlatformUser?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<PlatformUser?> ObtenerPorUsernameAsync(string username, CancellationToken ct = default);

    Task<bool> ExisteUsernameAsync(string username, int? excluirId = null, CancellationToken ct = default);

    Task<bool> ExisteEmailAsync(string email, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(PlatformUser usuario, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
