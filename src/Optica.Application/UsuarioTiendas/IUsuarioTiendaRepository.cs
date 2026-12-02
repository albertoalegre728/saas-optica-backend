using Optica.Domain.Entities;

namespace Optica.Application.UsuarioTiendas;

public interface IUsuarioTiendaRepository
{
    Task<UsuarioTienda?> ObtenerAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct = default);

    Task<bool> ExisteAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct = default);

    Task<IReadOnlyList<UsuarioTienda>> ListarPorUsuarioAsync(
        int organizacionId, int usuarioId, CancellationToken ct = default);

    Task AgregarAsync(UsuarioTienda asignacion, CancellationToken ct = default);

    Task EliminarAsync(UsuarioTienda asignacion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
