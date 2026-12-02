using System.Net.Mail;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Proveedor
{
    public int Id { get; private set; }

    public string Ruc { get; private set; } = string.Empty;

    public string RazonSocial { get; private set; } = string.Empty;

    public string? NombreComercial { get; private set; }

    public string? Direccion { get; private set; }

    public string? Telefono { get; private set; }

    public string? Celular { get; private set; }

    public string? Email { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Proveedor()
    {
    }

    public static Proveedor Crear(
        string ruc,
        string razonSocial,
        string? nombreComercial,
        string? direccion,
        string? telefono,
        string? celular,
        string? email,
        DateTimeOffset fechaCreacion)
    {
        return new Proveedor
        {
            Ruc = NormalizarRuc(ruc),
            RazonSocial = NormalizarRequerido(razonSocial, "La razón social"),
            NombreComercial = NormalizarOpcional(nombreComercial),
            Direccion = NormalizarOpcional(direccion),
            Telefono = NormalizarOpcional(telefono),
            Celular = NormalizarOpcional(celular),
            Email = NormalizarEmail(email),
            Activo = true,
            FechaCreacion = fechaCreacion
        };
    }

    public void Editar(
        string ruc,
        string razonSocial,
        string? nombreComercial,
        string? direccion,
        string? telefono,
        string? celular,
        string? email)
    {
        Ruc = NormalizarRuc(ruc);
        RazonSocial = NormalizarRequerido(razonSocial, "La razón social");
        NombreComercial = NormalizarOpcional(nombreComercial);
        Direccion = NormalizarOpcional(direccion);
        Telefono = NormalizarOpcional(telefono);
        Celular = NormalizarOpcional(celular);
        Email = NormalizarEmail(email);
    }

    public void Desactivar()
    {
        Activo = false;
    }

    public void Activar()
    {
        Activo = true;
    }

    public static string NormalizarRuc(string ruc)
    {
        if (string.IsNullOrWhiteSpace(ruc))
        {
            throw new ReglaDeDominioException("El RUC es obligatorio.");
        }

        var normalizado = ruc.Trim();

        if (normalizado.Length != 11 || !normalizado.All(char.IsAsciiDigit))
        {
            throw new ReglaDeDominioException("El RUC debe contener exactamente 11 dígitos numéricos.");
        }

        return normalizado;
    }

    private static string NormalizarRequerido(string? valor, string nombreCampo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ReglaDeDominioException($"{nombreCampo} es obligatoria.");
        }

        return valor.Trim();
    }

    private static string? NormalizarOpcional(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    private static string? NormalizarEmail(string? email)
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

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
