using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Organizacion
{
    public int Id { get; private set; }

    public string Ruc { get; private set; } = string.Empty;

    public string RazonSocial { get; private set; } = string.Empty;

    public string Direccion { get; private set; } = string.Empty;

    public string? Telefono { get; private set; }

    public string? Celular { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Organizacion()
    {
    }

    private Organizacion(
        string ruc,
        string razonSocial,
        string direccion,
        string? telefono,
        string? celular,
        DateTimeOffset fechaCreacion)
    {
        Ruc = ruc;
        RazonSocial = razonSocial;
        Direccion = direccion;
        Telefono = telefono;
        Celular = celular;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static Organizacion Crear(
        string ruc,
        string razonSocial,
        string direccion,
        string? telefono,
        string? celular,
        DateTimeOffset fechaCreacion)
    {
        return new Organizacion(
            NormalizarRuc(ruc),
            NormalizarRequerido(razonSocial, "La razón social"),
            NormalizarRequerido(direccion, "La dirección"),
            NormalizarOpcional(telefono),
            NormalizarOpcional(celular),
            fechaCreacion);
    }

    public void Editar(string ruc, string razonSocial, string direccion, string? telefono, string? celular)
    {
        Ruc = NormalizarRuc(ruc);
        RazonSocial = NormalizarRequerido(razonSocial, "La razón social");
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

    private static string NormalizarRequerido(string valor, string nombreCampo)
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

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
