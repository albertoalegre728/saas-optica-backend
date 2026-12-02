using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class CausaMovimiento
{
    public int Id { get; private set; }

    public string Descripcion { get; private set; } = string.Empty;

    public bool Activo { get; private set; }

    private CausaMovimiento()
    {
    }

    public static CausaMovimiento Crear(string descripcion)
    {
        return new CausaMovimiento
        {
            Descripcion = NormalizarDescripcion(descripcion),
            Activo = true
        };
    }

    public void Editar(string descripcion)
    {
        Descripcion = NormalizarDescripcion(descripcion);
    }

    public void Desactivar()
    {
        Activo = false;
    }

    public void Activar()
    {
        Activo = true;
    }

    public static string NormalizarDescripcion(string descripcion)
    {
        if (string.IsNullOrWhiteSpace(descripcion))
        {
            throw new ReglaDeDominioException("La descripción de la causa es obligatoria.");
        }

        return descripcion.Trim().ToUpperInvariant();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
