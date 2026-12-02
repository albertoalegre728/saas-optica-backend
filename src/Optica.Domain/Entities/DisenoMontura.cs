using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class DisenoMontura
{
    public const int LongitudMaximaDescripcion = 45;

    public int Id { get; private set; }

    public string Descripcion { get; private set; } = string.Empty;

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private DisenoMontura()
    {
    }

    public static DisenoMontura Crear(string descripcion, DateTimeOffset fechaCreacion)
    {
        return new DisenoMontura
        {
            Descripcion = NormalizarDescripcion(descripcion),
            Activo = true,
            FechaCreacion = fechaCreacion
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
            throw new ReglaDeDominioException("La descripción del diseño es obligatoria.");
        }

        var normalizada = descripcion.Trim();

        if (normalizada.Length > LongitudMaximaDescripcion)
        {
            throw new ReglaDeDominioException(
                $"La descripción del diseño no puede superar {LongitudMaximaDescripcion} caracteres.");
        }

        return normalizada;
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
