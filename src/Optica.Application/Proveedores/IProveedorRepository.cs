using Optica.Domain.Entities;

namespace Optica.Application.Proveedores;

public interface IProveedorRepository
{
    Task<Proveedor?> ObtenerPorRucAsync(string ruc, CancellationToken ct = default);

    Task<Proveedor?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<Proveedor>> ObtenerPorIdsAsync(
        IReadOnlyCollection<int> ids, CancellationToken ct = default);

    Task<bool> ExisteRucAsync(string ruc, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(Proveedor proveedor, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
