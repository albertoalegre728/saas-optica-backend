using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Familia
{
    public const int LongitudMaximaNombre = 100;

    public int Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public string? Descripcion { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Familia()
    {
    }

    public static Familia Crear(string nombre, string? descripcion, DateTimeOffset fechaCreacion)
    {
        return new Familia
        {
            Nombre = NormalizarNombre(nombre),
            Descripcion = NormalizarDescripcion(descripcion),
            Activo = true,
            FechaCreacion = fechaCreacion
        };
    }

    public void Editar(string nombre, string? descripcion)
    {
        Nombre = NormalizarNombre(nombre);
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

    public static string NormalizarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ReglaDeDominioException("El nombre de la familia es obligatorio.");
        }

        var normalizado = nombre.Trim();

        if (normalizado.Length > LongitudMaximaNombre)
        {
            throw new ReglaDeDominioException(
                $"El nombre de la familia no puede superar {LongitudMaximaNombre} caracteres.");
        }

        return normalizado;
    }

    private static string? NormalizarDescripcion(string? descripcion)
    {
        return string.IsNullOrWhiteSpace(descripcion) ? null : descripcion.Trim();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
