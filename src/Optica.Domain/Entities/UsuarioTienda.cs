using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class UsuarioTienda
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public int UsuarioId { get; private set; }

    public int TiendaId { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private UsuarioTienda()
    {
    }

    private UsuarioTienda(int organizacionId, int usuarioId, int tiendaId, DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        UsuarioId = usuarioId;
        TiendaId = tiendaId;
        FechaCreacion = fechaCreacion;
    }

    public static UsuarioTienda Crear(
        int organizacionId, int usuarioId, int tiendaId, DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización de la asignación es obligatoria.");
        }

        if (usuarioId <= 0)
        {
            throw new ReglaDeDominioException("El usuario de la asignación es obligatorio.");
        }

        if (tiendaId <= 0)
        {
            throw new ReglaDeDominioException("La tienda de la asignación es obligatoria.");
        }

        return new UsuarioTienda(organizacionId, usuarioId, tiendaId, fechaCreacion);
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
