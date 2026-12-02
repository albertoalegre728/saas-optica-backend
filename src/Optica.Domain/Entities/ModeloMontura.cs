using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class ModeloMontura
{
    public const int LongitudMaximaNombre = 45;

    public int Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public int MarcaId { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private ModeloMontura()
    {
    }

    public static ModeloMontura Crear(string nombre, int marcaId, DateTimeOffset fechaCreacion)
    {
        return new ModeloMontura
        {
            Nombre = NormalizarNombre(nombre),
            MarcaId = ValidarMarcaId(marcaId),
            Activo = true,
            FechaCreacion = fechaCreacion
        };
    }

    public void Editar(string nombre, int marcaId)
    {
        Nombre = NormalizarNombre(nombre);
        MarcaId = ValidarMarcaId(marcaId);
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
            throw new ReglaDeDominioException("El nombre del modelo es obligatorio.");
        }

        var normalizado = nombre.Trim();

        if (normalizado.Length > LongitudMaximaNombre)
        {
            throw new ReglaDeDominioException(
                $"El nombre del modelo no puede superar {LongitudMaximaNombre} caracteres.");
        }

        return normalizado;
    }

    private static int ValidarMarcaId(int marcaId)
    {
        if (marcaId <= 0)
        {
            throw new ReglaDeDominioException("La marca del modelo es obligatoria.");
        }

        return marcaId;
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
