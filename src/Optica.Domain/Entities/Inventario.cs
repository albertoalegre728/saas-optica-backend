using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Inventario
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public int ProductoId { get; private set; }

    public int UbicacionId { get; private set; }

    public int Cantidad { get; private set; }

    private Inventario()
    {
    }

    public static Inventario Crear(int organizacionId, int productoId, int ubicacionId)
    {
        if (organizacionId <= 0 || productoId <= 0 || ubicacionId <= 0)
        {
            throw new ReglaDeDominioException(
                "La organización, el producto y la ubicación del saldo son obligatorios.");
        }

        return new Inventario
        {
            OrganizacionId = organizacionId,
            ProductoId = productoId,
            UbicacionId = ubicacionId,
            Cantidad = 0
        };
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
