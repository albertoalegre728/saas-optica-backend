using System.Net.Mail;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class PlatformUser
{
    public int Id { get; private set; }

    public string Username { get; private set; } = string.Empty;

    public string Email { get; private set; } = string.Empty;

    public string PasswordHash { get; private set; } = string.Empty;

    public string Nombre { get; private set; } = string.Empty;

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private PlatformUser()
    {
    }

    private PlatformUser(string username, string email, string passwordHash, string nombre, DateTimeOffset fechaCreacion)
    {
        Username = username;
        Email = email;
        PasswordHash = passwordHash;
        Nombre = nombre;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static PlatformUser Crear(
        string username,
        string email,
        string passwordHash,
        string nombre,
        DateTimeOffset fechaCreacion)
    {
        return new PlatformUser(
            NormalizarUsername(username),
            NormalizarEmail(email),
            ValidarPasswordHash(passwordHash),
            NormalizarNombre(nombre),
            fechaCreacion);
    }

    public void EditarDatos(string username, string email, string nombre)
    {
        Username = NormalizarUsername(username);
        Email = NormalizarEmail(email);
        Nombre = NormalizarNombre(nombre);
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
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ReglaDeDominioException("El nombre de usuario es obligatorio.");
        }

        return username.Trim();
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

    public static string NormalizarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ReglaDeDominioException("El nombre es obligatorio.");
        }

        return nombre.Trim();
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
