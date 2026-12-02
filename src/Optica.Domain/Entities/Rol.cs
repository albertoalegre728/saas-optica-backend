using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Rol
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public string? Descripcion { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Rol()
    {
    }

    private Rol(int organizacionId, string nombre, string? descripcion, DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        Nombre = nombre;
        Descripcion = descripcion;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static Rol Crear(int organizacionId, string nombre, string? descripcion, DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización del rol es obligatoria.");
        }

        return new Rol(
            organizacionId,
            NormalizarNombre(nombre),
            NormalizarOpcional(descripcion),
            fechaCreacion);
    }

    public void Editar(string nombre, string? descripcion)
    {
        Nombre = NormalizarNombre(nombre);
        Descripcion = NormalizarOpcional(descripcion);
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
            throw new ReglaDeDominioException("El nombre del rol es obligatorio.");
        }

        return nombre.Trim();
    }

    private static string? NormalizarOpcional(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
