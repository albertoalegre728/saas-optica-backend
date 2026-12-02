using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class MarcaMontura
{
    public const int LongitudMaximaNombre = 45;

    public int Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private MarcaMontura()
    {
    }

    public static MarcaMontura Crear(string nombre, DateTimeOffset fechaCreacion)
    {
        return new MarcaMontura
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
            throw new ReglaDeDominioException("El nombre de la marca es obligatorio.");
        }

        var normalizado = nombre.Trim();

        if (normalizado.Length > LongitudMaximaNombre)
        {
            throw new ReglaDeDominioException(
                $"El nombre de la marca no puede superar {LongitudMaximaNombre} caracteres.");
        }

        return normalizado;
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
