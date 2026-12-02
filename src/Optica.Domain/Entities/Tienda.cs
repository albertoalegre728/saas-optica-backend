using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Tienda
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public string Direccion { get; private set; } = string.Empty;

    public string? Telefono { get; private set; }

    public string? Celular { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Tienda()
    {
    }

    private Tienda(
        int organizacionId,
        string nombre,
        string direccion,
        string? telefono,
        string? celular,
        DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        Nombre = nombre;
        Direccion = direccion;
        Telefono = telefono;
        Celular = celular;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static Tienda Crear(
        int organizacionId,
        string nombre,
        string direccion,
        string? telefono,
        string? celular,
        DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización de la tienda es obligatoria.");
        }

        return new Tienda(
            organizacionId,
            NormalizarRequerido(nombre, "El nombre"),
            NormalizarRequerido(direccion, "La dirección"),
            NormalizarOpcional(telefono),
            NormalizarOpcional(celular),
            fechaCreacion);
    }

    public void Editar(string nombre, string direccion, string? telefono, string? celular)
    {
        Nombre = NormalizarRequerido(nombre, "El nombre");
        Direccion = NormalizarRequerido(direccion, "La dirección");
        Telefono = NormalizarOpcional(telefono);
        Celular = NormalizarOpcional(celular);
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
        return NormalizarRequerido(nombre, "El nombre");
    }

    private static string NormalizarRequerido(string? valor, string nombreCampo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ReglaDeDominioException($"{nombreCampo} es obligatorio.");
        }

        return valor.Trim();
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
