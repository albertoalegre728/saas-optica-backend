using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class IndiceRefraccion
{
    public const int LongitudMaximaNombre = 45;
    public const int LongitudMaximaDescripcion = 45;

    public int Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public string? Descripcion { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private IndiceRefraccion()
    {
    }

    public static IndiceRefraccion Crear(string nombre, string? descripcion, DateTimeOffset fechaCreacion)
    {
        return new IndiceRefraccion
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
            throw new ReglaDeDominioException("El nombre del índice de refracción es obligatorio.");
        }

        var normalizado = nombre.Trim();

        if (normalizado.Length > LongitudMaximaNombre)
        {
            throw new ReglaDeDominioException(
                $"El nombre del índice de refracción no puede superar {LongitudMaximaNombre} caracteres.");
        }

        return normalizado;
    }

    private static string? NormalizarDescripcion(string? descripcion)
    {
        if (string.IsNullOrWhiteSpace(descripcion))
        {
            return null;
        }

        var normalizada = descripcion.Trim();

        if (normalizada.Length > LongitudMaximaDescripcion)
        {
            throw new ReglaDeDominioException(
                $"La descripción no puede superar {LongitudMaximaDescripcion} caracteres.");
        }

        return normalizada;
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
