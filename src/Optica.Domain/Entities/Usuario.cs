using System.Net.Mail;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Usuario
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public string Username { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Usuario()
    {
    }

    private Usuario(
        int organizacionId,
        string username,
        string email,
        string passwordHash,
        string nombre,
        DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        Username = username;
        Email = email;
        PasswordHash = passwordHash;
        Nombre = nombre;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static Usuario Crear(
        int organizacionId,
        string username,
        string email,
        string passwordHash,
        string nombre,
        DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización del usuario es obligatoria.");
        }

        return new Usuario(
            organizacionId,
            NormalizarUsername(username),
            NormalizarEmail(email),
            ValidarPasswordHash(passwordHash),
            NormalizarRequerido(nombre, "El nombre"),
            fechaCreacion);
    }

    public void Editar(string username, string email, string nombre)
    {
        Username = NormalizarUsername(username);
        Email = NormalizarEmail(email);
        Nombre = NormalizarRequerido(nombre, "El nombre");
    }

    public void EstablecerPasswordHash(string passwordHash)
    {
        PasswordHash = ValidarPasswordHash(passwordHash);
    }

    public void Desactivar()
    {
        Activo = false;
    }

    public void Activar()
    {
        Activo = true;
    }

    public static string NormalizarUsername(string username)
    {
        return NormalizarRequerido(username, "El nombre de usuario");
    }

    public static string NormalizarEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            throw new ReglaDeDominioException("El correo electrónico es obligatorio.");
        }

        var normalizado = email.Trim().ToLowerInvariant();

        if (!MailAddress.TryCreate(normalizado, out _))
        {
            throw new ReglaDeDominioException("El correo electrónico no tiene un formato válido.");
        }

        return normalizado;
    }

    private static string NormalizarRequerido(string? valor, string nombreCampo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ReglaDeDominioException($"{nombreCampo} es obligatorio.");
        }

        return valor.Trim();
    }

    private static string ValidarPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ReglaDeDominioException("Las credenciales del usuario son obligatorias.");
        }

        return passwordHash;
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
