using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class MotivoAnulacionVenta
{
    public int Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private MotivoAnulacionVenta()
    {
    }

    public static MotivoAnulacionVenta Crear(string nombre, DateTimeOffset fechaCreacion)
    {
        return new MotivoAnulacionVenta
        {
            Nombre = NormalizarNombre(nombre),
            Activo = true,
            FechaCreacion = fechaCreacion
        };
    }

    public void Editar(string nombre)
    {
        Nombre = NormalizarNombre(nombre);
    }

    public void Desactivar()
    {
        Activo = false;
    }

    public void Activar()
    {
        Activo = true;
    }

    public static string NormalizarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ReglaDeDominioException(
                "El nombre del motivo de anulación es obligatorio.");
        }

        return nombre.Trim();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
