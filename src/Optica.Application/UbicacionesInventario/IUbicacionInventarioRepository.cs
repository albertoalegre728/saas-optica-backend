using Optica.Domain.Entities;

namespace Optica.Application.UbicacionesInventario;

public interface IUbicacionInventarioRepository
{
    Task<IReadOnlyList<UbicacionInventario>> ListarAsync(
        int tiendaId, bool? activo, CancellationToken ct = default);

    Task<UbicacionInventario?> ObtenerAsync(
        int tiendaId, int id, CancellationToken ct = default);

    Task<UbicacionInventario?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(
        int tiendaId, string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(UbicacionInventario ubicacion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
