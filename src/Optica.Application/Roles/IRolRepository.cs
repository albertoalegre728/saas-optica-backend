using Optica.Domain.Entities;

namespace Optica.Application.Roles;

public interface IRolRepository
{
    Task<IReadOnlyList<Rol>> ListarAsync(int organizacionId, CancellationToken ct = default);

    Task<Rol?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(
        int organizacionId, string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(Rol rol, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
