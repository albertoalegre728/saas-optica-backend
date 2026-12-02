using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Laboratorio
{
    public int Id { get; private set; }

    public int ProveedorId { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Laboratorio()
    {
    }

    public static Laboratorio Crear(int proveedorId, DateTimeOffset fechaCreacion)
    {
        if (proveedorId <= 0)
        {
            throw new ReglaDeDominioException("El proveedor del laboratorio es obligatorio.");
        }

        return new Laboratorio
        {
            ProveedorId = proveedorId,
            Activo = true,
            FechaCreacion = fechaCreacion
        };
    }

    public void Desactivar()
    {
        Activo = false;
    }

    public void Activar()
    {
        Activo = true;
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
