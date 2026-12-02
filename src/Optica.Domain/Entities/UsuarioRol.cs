using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class UsuarioRol
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public int UsuarioId { get; private set; }

    public int RolId { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private UsuarioRol()
    {
    }

    private UsuarioRol(int organizacionId, int usuarioId, int rolId, DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        UsuarioId = usuarioId;
        RolId = rolId;
        FechaCreacion = fechaCreacion;
    }

    public static UsuarioRol Crear(int organizacionId, int usuarioId, int rolId, DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización de la asignación es obligatoria.");
        }

        if (usuarioId <= 0)
        {
            throw new ReglaDeDominioException("El usuario de la asignación es obligatorio.");
        }

        if (rolId <= 0)
        {
            throw new ReglaDeDominioException("El rol de la asignación es obligatorio.");
        }

        return new UsuarioRol(organizacionId, usuarioId, rolId, fechaCreacion);
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
