using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class TrabajadorTienda
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public int TrabajadorId { get; private set; }

    public int TiendaId { get; private set; }

    public DateOnly FechaInicio { get; private set; }

    public DateOnly? FechaFin { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private TrabajadorTienda()
    {
    }

    private TrabajadorTienda(
        int organizacionId,
        int trabajadorId,
        int tiendaId,
        DateOnly fechaInicio,
        DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        TrabajadorId = trabajadorId;
        TiendaId = tiendaId;
        FechaInicio = fechaInicio;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static TrabajadorTienda Crear(
        int organizacionId,
        int trabajadorId,
        int tiendaId,
        DateOnly fechaInicio,
        DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización de la asignación es obligatoria.");
        }

        if (trabajadorId <= 0)
        {
            throw new ReglaDeDominioException("El trabajador de la asignación es obligatorio.");
        }

        if (tiendaId <= 0)
        {
            throw new ReglaDeDominioException("La tienda de la asignación es obligatoria.");
        }

        return new TrabajadorTienda(organizacionId, trabajadorId, tiendaId, fechaInicio, fechaCreacion);
    }

    public void Finalizar(DateOnly fechaFin)
    {
        Activo = false;
        FechaFin = fechaFin;
    }

    public void Reactivar()
    {
        Activo = true;
        FechaFin = null;
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
