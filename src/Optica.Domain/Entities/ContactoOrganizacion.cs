using System.Net.Mail;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class ContactoOrganizacion
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public string Nombres { get; private set; } = string.Empty;

    public string ApellidoPaterno { get; private set; } = string.Empty;

    public string ApellidoMaterno { get; private set; } = string.Empty;

    public string Dni { get; private set; } = string.Empty;

    public string? Email { get; private set; }

    public string? Telefono { get; private set; }

    public string? Celular { get; private set; }

    public string? Cargo { get; private set; }

    public bool EsPrincipal { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private ContactoOrganizacion()
    {
    }

    private ContactoOrganizacion(
        int organizacionId,
        string nombres,
        string apellidoPaterno,
        string apellidoMaterno,
        string dni,
        string? email,
        string? telefono,
        string? celular,
        string? cargo,
        bool esPrincipal,
        DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        Nombres = nombres;
        ApellidoPaterno = apellidoPaterno;
        ApellidoMaterno = apellidoMaterno;
        Dni = dni;
        Email = email;
        Telefono = telefono;
        Celular = celular;
        Cargo = cargo;
        EsPrincipal = esPrincipal;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static ContactoOrganizacion Crear(
        int organizacionId,
        string nombres,
        string apellidoPaterno,
        string apellidoMaterno,
        string dni,
        string? email,
        string? telefono,
        string? celular,
        string? cargo,
        bool esPrincipal,
        DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización del contacto es obligatoria.");
        }

        return new ContactoOrganizacion(
            organizacionId,
            NormalizarRequerido(nombres, "El nombre"),
            NormalizarRequerido(apellidoPaterno, "El apellido paterno"),
            NormalizarRequerido(apellidoMaterno, "El apellido materno"),
            NormalizarDni(dni),
            NormalizarEmail(email),
            NormalizarOpcional(telefono),
            NormalizarOpcional(celular),
            NormalizarOpcional(cargo),
            esPrincipal,
            fechaCreacion);
    }

    public void Editar(
        string nombres,
        string apellidoPaterno,
        string apellidoMaterno,
        string dni,
        string? email,
        string? telefono,
        string? celular,
        string? cargo,
        bool esPrincipal)
    {
        Nombres = NormalizarRequerido(nombres, "El nombre");
        ApellidoPaterno = NormalizarRequerido(apellidoPaterno, "El apellido paterno");
        ApellidoMaterno = NormalizarRequerido(apellidoMaterno, "El apellido materno");
        Dni = NormalizarDni(dni);
        Email = NormalizarEmail(email);
        Telefono = NormalizarOpcional(telefono);
        Celular = NormalizarOpcional(celular);
        Cargo = NormalizarOpcional(cargo);
        EsPrincipal = esPrincipal;
    }

    public void QuitarPrincipal()
    {
        EsPrincipal = false;
    }

    public void Desactivar()
    {
        Activo = false;
        EsPrincipal = false;
    }

    public void Activar()
    {
        Activo = true;
    }

    public static string NormalizarDni(string dni)
    {
        if (string.IsNullOrWhiteSpace(dni))
        {
            throw new ReglaDeDominioException("El DNI es obligatorio.");
        }

        var normalizado = dni.Trim();

        if (normalizado.Length != 8 || !normalizado.All(char.IsAsciiDigit))
        {
            throw new ReglaDeDominioException("El DNI debe contener exactamente 8 dígitos numéricos.");
        }

        return normalizado;
    }

    public static string? NormalizarEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var normalizado = email.Trim();

        if (!MailAddress.TryCreate(normalizado, out _))
        {
            throw new ReglaDeDominioException("El correo electrónico no tiene un formato válido.");
        }

        return normalizado;
    }

    private static string NormalizarRequerido(string valor, string nombreCampo)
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
