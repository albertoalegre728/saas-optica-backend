using Optica.Domain.Entities;

namespace Optica.Application.Tiendas;

public interface ITiendaRepository
{
    Task<IReadOnlyList<Tienda>> ListarAsync(int organizacionId, bool? activo, CancellationToken ct = default);

    Task<Tienda?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(
        int organizacionId, string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(Tienda tienda, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
