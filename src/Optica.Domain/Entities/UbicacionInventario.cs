using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class UbicacionInventario
{
    public int Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public int TiendaId { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private UbicacionInventario()
    {
    }

    public static UbicacionInventario Crear(
        int tiendaId, string nombre, DateTimeOffset fechaCreacion)
    {
        if (tiendaId <= 0)
        {
            throw new ReglaDeDominioException("La tienda de la ubicación es obligatoria.");
        }

        return new UbicacionInventario
        {
            Nombre = NormalizarNombre(nombre),
            TiendaId = tiendaId,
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
            throw new ReglaDeDominioException("El nombre de la ubicación es obligatorio.");
        }

        return nombre.Trim().ToUpperInvariant();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
