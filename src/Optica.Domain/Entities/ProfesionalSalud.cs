using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class ProfesionalSalud
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public int TrabajadorId { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private ProfesionalSalud()
    {
    }

    private ProfesionalSalud(int organizacionId, int trabajadorId, DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        TrabajadorId = trabajadorId;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static ProfesionalSalud Crear(int organizacionId, int trabajadorId, DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización del profesional es obligatoria.");
        }

        if (trabajadorId <= 0)
        {
            throw new ReglaDeDominioException("El trabajador del profesional es obligatorio.");
        }

        return new ProfesionalSalud(organizacionId, trabajadorId, fechaCreacion);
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
