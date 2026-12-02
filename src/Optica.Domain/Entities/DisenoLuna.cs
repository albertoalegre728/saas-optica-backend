using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class DisenoLuna
{
    public const int LongitudMaximaNombre = 45;
    public const int LongitudMaximaDescripcion = 45;

    public int Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public string? Descripcion { get; private set; }

    private DisenoLuna()
    {
    }

    public static DisenoLuna Crear(string nombre, string? descripcion)
    {
        return new DisenoLuna
        {
            Nombre = NormalizarNombre(nombre),
            Descripcion = NormalizarDescripcion(descripcion)
        };
    }

    public void Editar(string nombre, string? descripcion)
    {
        Nombre = NormalizarNombre(nombre);
        Descripcion = NormalizarDescripcion(descripcion);
    }

    public static string NormalizarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ReglaDeDominioException("El nombre del diseño de luna es obligatorio.");
        }

        var normalizado = nombre.Trim();

        if (normalizado.Length > LongitudMaximaNombre)
        {
            throw new ReglaDeDominioException(
                $"El nombre del diseño de luna no puede superar {LongitudMaximaNombre} caracteres.");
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
                $"La descripción del diseño de luna no puede superar {LongitudMaximaDescripcion} caracteres.");
        }

        return normalizada;
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
