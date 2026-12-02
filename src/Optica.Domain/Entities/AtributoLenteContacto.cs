using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class AtributoLenteContacto
{
    public int Id { get; private set; }

    public int ProductoId { get; private set; }

    public int TipoUsoId { get; private set; }

    private AtributoLenteContacto()
    {
    }

    public static AtributoLenteContacto Crear(int productoId, int tipoUsoId)
    {
        if (productoId <= 0)
        {
            throw new ReglaDeDominioException(
                "El producto de los atributos de lente de contacto es obligatorio.");
        }

        if (tipoUsoId <= 0)
        {
            throw new ReglaDeDominioException("El tipo de uso del lente de contacto es obligatorio.");
        }

        return new AtributoLenteContacto
        {
            ProductoId = productoId,
            TipoUsoId = tipoUsoId
        };
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
