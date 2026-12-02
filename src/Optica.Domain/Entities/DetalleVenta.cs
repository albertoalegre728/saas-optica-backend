using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class DetalleVenta
{
    public int Id { get; private set; }

    public int VentaId { get; private set; }

    public int ProductoId { get; private set; }

    public string Descripcion { get; private set; } = string.Empty;

    public int Cantidad { get; private set; }

    public decimal PrecioUnitario { get; private set; }

    public decimal PrecioCostoUnitario { get; private set; }

    public decimal Descuento { get; private set; }

    public decimal Importe { get; private set; }

    public decimal Utilidad { get; private set; }

    private DetalleVenta()
    {
    }

    public static DetalleVenta Crear(
        int ventaId,
        int productoId,
        string descripcion,
        int cantidad,
        decimal precioUnitario,
        decimal precioCostoUnitario,
        decimal descuento)
    {
        if (ventaId <= 0 || productoId <= 0)
        {
            throw new ReglaDeDominioException(
                "La venta y el producto del detalle son obligatorios.");
        }

        var (importe, utilidad) = CalcularLinea(
            cantidad, precioUnitario, precioCostoUnitario, descuento);

        return new DetalleVenta
        {
            VentaId = ventaId,
            ProductoId = productoId,
            Descripcion = NormalizarDescripcion(descripcion),
            Cantidad = cantidad,
            PrecioUnitario = precioUnitario,
            PrecioCostoUnitario = precioCostoUnitario,
            Descuento = descuento,
            Importe = importe,
            Utilidad = utilidad
        };
    }

    public static (decimal Importe, decimal Utilidad) CalcularLinea(
        int cantidad,
        decimal precioUnitario,
        decimal precioCostoUnitario,
        decimal descuento)
    {
        if (cantidad <= 0)
        {
            throw new ReglaDeDominioException(
                "La cantidad debe ser un entero mayor que cero.");
        }

        if (precioUnitario < 0)
        {
            throw new ReglaDeDominioException(
                "El precio unitario no puede ser negativo.");
        }

        if (precioCostoUnitario < 0)
        {
            throw new ReglaDeDominioException(
                "El costo unitario no puede ser negativo.");
        }

        if (descuento < 0)
        {
            throw new ReglaDeDominioException(
                "El descuento no puede ser negativo.");
        }

        var bruto = cantidad * precioUnitario;

        if (descuento > bruto)
        {
            throw new ReglaDeDominioException(
                "El descuento no puede superar el importe bruto de la línea.");
        }

        var importe = bruto - descuento;
        var utilidad = importe - (cantidad * precioCostoUnitario);

        return (importe, utilidad);
    }

    private static string NormalizarDescripcion(string descripcion)
    {
        if (string.IsNullOrWhiteSpace(descripcion))
        {
            throw new ReglaDeDominioException(
                "La descripción del detalle es obligatoria.");
        }

        return descripcion.Trim();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
