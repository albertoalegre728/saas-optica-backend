using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class OrganizacionProducto
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public int ProductoId { get; private set; }

    public decimal PrecioCompra { get; private set; }

    public decimal PrecioVenta { get; private set; }

    public bool ManejaInventario { get; private set; }

    private OrganizacionProducto()
    {
    }

    public static OrganizacionProducto Crear(
        int organizacionId,
        int productoId,
        decimal precioCompra,
        decimal precioVenta,
        bool manejaInventario)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización de la asociación es obligatoria.");
        }

        if (productoId <= 0)
        {
            throw new ReglaDeDominioException("El producto de la asociación es obligatorio.");
        }

        if (precioCompra < 0)
        {
            throw new ReglaDeDominioException("El precio de compra no puede ser negativo.");
        }

        if (precioVenta < 0)
        {
            throw new ReglaDeDominioException("El precio de venta no puede ser negativo.");
        }

        return new OrganizacionProducto
        {
            OrganizacionId = organizacionId,
            ProductoId = productoId,
            PrecioCompra = precioCompra,
            PrecioVenta = precioVenta,
            ManejaInventario = manejaInventario
        };
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
