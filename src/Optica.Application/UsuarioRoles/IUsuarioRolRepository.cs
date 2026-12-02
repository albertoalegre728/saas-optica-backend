using Optica.Domain.Entities;

namespace Optica.Application.UsuarioRoles;

public interface IUsuarioRolRepository
{
    Task<UsuarioRol?> ObtenerAsync(
        int organizacionId, int usuarioId, int rolId, CancellationToken ct = default);

    Task<bool> ExisteAsync(
        int organizacionId, int usuarioId, int rolId, CancellationToken ct = default);

    Task<IReadOnlyList<UsuarioRol>> ListarPorUsuarioAsync(
        int organizacionId, int usuarioId, CancellationToken ct = default);

    Task<IReadOnlyList<UsuarioRol>> ListarPorRolAsync(
        int organizacionId, int rolId, CancellationToken ct = default);

    Task AgregarAsync(UsuarioRol asignacion, CancellationToken ct = default);

    Task EliminarAsync(UsuarioRol asignacion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
