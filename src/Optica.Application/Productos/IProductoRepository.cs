using Optica.Domain.Entities;

namespace Optica.Application.Productos;

public interface IProductoRepository
{
    Task<bool> ExisteCodigoAsync(
        string codigo, int organizacionCreadoraId, CancellationToken ct = default);

    Task<Producto?> ObtenerDisponibleEnOrganizacionAsync(
        int organizacionId, int productoId, CancellationToken ct = default);

    Task<Producto?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<decimal?> ObtenerPrecioCompraAsync(
        int organizacionId, int productoId, CancellationToken ct = default);

    Task AgregarProductoAsync(Producto producto, CancellationToken ct = default);

    Task AgregarOrganizacionProductoAsync(
        OrganizacionProducto asociacion, CancellationToken ct = default);

    Task AgregarAtributoLunaAsync(AtributoLuna atributo, CancellationToken ct = default);

    Task AgregarAtributoMonturaAsync(AtributoMontura atributo, CancellationToken ct = default);

    Task AgregarAtributoLenteContactoAsync(
        AtributoLenteContacto atributo, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
