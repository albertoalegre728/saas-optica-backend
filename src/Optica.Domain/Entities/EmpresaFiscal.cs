using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class EmpresaFiscal
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public string Ruc { get; private set; } = string.Empty;

    public string RazonSocial { get; private set; } = string.Empty;

    public string? NombreComercial { get; private set; }

    public string DireccionFiscal { get; private set; } = string.Empty;

    public string? Telefono { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private EmpresaFiscal()
    {
    }

    private EmpresaFiscal(
        int organizacionId,
        string ruc,
        string razonSocial,
        string? nombreComercial,
        string direccionFiscal,
        string? telefono,
        DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        Ruc = ruc;
        RazonSocial = razonSocial;
        NombreComercial = nombreComercial;
        DireccionFiscal = direccionFiscal;
        Telefono = telefono;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static EmpresaFiscal Crear(
        int organizacionId,
        string ruc,
        string razonSocial,
        string? nombreComercial,
        string direccionFiscal,
        string? telefono,
        DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización de la empresa fiscal es obligatoria.");
        }

        return new EmpresaFiscal(
            organizacionId,
            NormalizarRuc(ruc),
            NormalizarRequerido(razonSocial, "La razón social"),
            NormalizarOpcional(nombreComercial),
            NormalizarRequerido(direccionFiscal, "La dirección fiscal"),
            NormalizarOpcional(telefono),
            fechaCreacion);
    }

    public void Editar(
        string ruc,
        string razonSocial,
        string? nombreComercial,
        string direccionFiscal,
        string? telefono)
    {
        Ruc = NormalizarRuc(ruc);
        RazonSocial = NormalizarRequerido(razonSocial, "La razón social");
        NombreComercial = NormalizarOpcional(nombreComercial);
        DireccionFiscal = NormalizarRequerido(direccionFiscal, "La dirección fiscal");
        Telefono = NormalizarOpcional(telefono);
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

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
