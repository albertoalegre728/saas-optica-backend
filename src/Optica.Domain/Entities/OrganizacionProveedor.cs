using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class OrganizacionProveedor
{
    public int OrganizacionId { get; private set; }

    public int ProveedorId { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaAsociacion { get; private set; }

    private OrganizacionProveedor()
    {
    }

    public static OrganizacionProveedor Crear(int organizacionId, int proveedorId, DateTimeOffset fechaAsociacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización de la asociación es obligatoria.");
        }

        if (proveedorId <= 0)
        {
            throw new ReglaDeDominioException("El proveedor de la asociación es obligatorio.");
        }

        return new OrganizacionProveedor
        {
            OrganizacionId = organizacionId,
            ProveedorId = proveedorId,
            Activo = true,
            FechaAsociacion = fechaAsociacion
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
}
