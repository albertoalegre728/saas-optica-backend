using System.Net.Mail;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Trabajador
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public TipoDocumentoTrabajador TipoDocumento { get; private set; }

    public string NumeroDocumento { get; private set; } = string.Empty;

    public string Nombres { get; private set; } = string.Empty;

    public string ApellidoPaterno { get; private set; } = string.Empty;

    public string ApellidoMaterno { get; private set; } = string.Empty;

    public DateOnly? FechaNacimiento { get; private set; }

    public string? Direccion { get; private set; }

    public string? Telefono { get; private set; }

    public string? Celular { get; private set; }

    public string? Email { get; private set; }

    public string Cargo { get; private set; } = string.Empty;

    public Sexo? Sexo { get; private set; }

    public DateOnly FechaIngreso { get; private set; }

    public DateOnly? FechaCese { get; private set; }

    public int? UsuarioId { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Trabajador()
    {
    }

    private Trabajador(
        int organizacionId,
        TipoDocumentoTrabajador tipoDocumento,
        string numeroDocumento,
        string nombres,
        string apellidoPaterno,
        string apellidoMaterno,
        DateOnly? fechaNacimiento,
        string? direccion,
        string? telefono,
        string? celular,
        string? email,
        string cargo,
        Sexo? sexo,
        DateOnly fechaIngreso,
        DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        TipoDocumento = tipoDocumento;
        NumeroDocumento = numeroDocumento;
        Nombres = nombres;
        ApellidoPaterno = apellidoPaterno;
        ApellidoMaterno = apellidoMaterno;
        FechaNacimiento = fechaNacimiento;
        Direccion = direccion;
        Telefono = telefono;
        Celular = celular;
        Email = email;
        Cargo = cargo;
        Sexo = sexo;
        FechaIngreso = fechaIngreso;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static Trabajador Crear(
        int organizacionId,
        TipoDocumentoTrabajador tipoDocumento,
        string numeroDocumento,
        string nombres,
        string apellidoPaterno,
        string apellidoMaterno,
        DateOnly? fechaNacimiento,
        string? direccion,
        string? telefono,
        string? celular,
        string? email,
        string cargo,
        Sexo? sexo,
        DateOnly fechaIngreso,
        DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización del trabajador es obligatoria.");
        }

        ValidarSexo(sexo);

        return new Trabajador(
            organizacionId,
            tipoDocumento,
            NormalizarDocumento(tipoDocumento, numeroDocumento),
            NormalizarRequerido(nombres, "El nombre"),
            NormalizarRequerido(apellidoPaterno, "El apellido paterno"),
            NormalizarRequerido(apellidoMaterno, "El apellido materno"),
            fechaNacimiento,
            NormalizarOpcional(direccion),
            NormalizarOpcional(telefono),
            NormalizarOpcional(celular),
            NormalizarEmail(email),
            NormalizarRequerido(cargo, "El cargo"),
            sexo,
            fechaIngreso,
            fechaCreacion);
    }

    public void Editar(
        TipoDocumentoTrabajador tipoDocumento,
        string numeroDocumento,
        string nombres,
        string apellidoPaterno,
        string apellidoMaterno,
        DateOnly? fechaNacimiento,
        string? direccion,
        string? telefono,
        string? celular,
        string? email,
        string cargo,
        Sexo? sexo,
        DateOnly fechaIngreso)
    {
        ValidarSexo(sexo);

        TipoDocumento = tipoDocumento;
        NumeroDocumento = NormalizarDocumento(tipoDocumento, numeroDocumento);
        Nombres = NormalizarRequerido(nombres, "El nombre");
        ApellidoPaterno = NormalizarRequerido(apellidoPaterno, "El apellido paterno");
        ApellidoMaterno = NormalizarRequerido(apellidoMaterno, "El apellido materno");
        FechaNacimiento = fechaNacimiento;
        Direccion = NormalizarOpcional(direccion);
        Telefono = NormalizarOpcional(telefono);
        Celular = NormalizarOpcional(celular);
        Email = NormalizarEmail(email);
        Cargo = NormalizarRequerido(cargo, "El cargo");
        Sexo = sexo;
        FechaIngreso = fechaIngreso;
    }

    public void Desactivar(DateOnly fechaCese)
    {
        Activo = false;
        FechaCese = fechaCese;
    }

    public void Activar()
    {
        Activo = true;
        FechaCese = null;
    }

    public void AsociarUsuario(int usuarioId)
    {
        if (usuarioId <= 0)
        {
            throw new ReglaDeDominioException("El usuario de la asociación es obligatorio.");
        }

        UsuarioId = usuarioId;
    }

    public void DesasociarUsuario()
    {
        UsuarioId = null;
    }

    public static string NormalizarDocumento(TipoDocumentoTrabajador tipoDocumento, string numeroDocumento)
    {
        if (!Enum.IsDefined(tipoDocumento))
        {
            throw new ReglaDeDominioException("El tipo de documento es obligatorio.");
        }

        if (string.IsNullOrWhiteSpace(numeroDocumento))
        {
            throw new ReglaDeDominioException("El número de documento es obligatorio.");
        }

        var normalizado = numeroDocumento.Trim();

        if (tipoDocumento == TipoDocumentoTrabajador.DNI
            && (normalizado.Length != 8 || !normalizado.All(char.IsAsciiDigit)))
        {
            throw new ReglaDeDominioException("El DNI debe contener exactamente 8 dígitos numéricos.");
        }

        return normalizado;
    }

    private static void ValidarSexo(Sexo? sexo)
    {
        if (sexo is not null && !Enum.IsDefined(sexo.Value))
        {
            throw new ReglaDeDominioException("El sexo indicado no es válido.");
        }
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

    private static string? NormalizarEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        var normalizado = email.Trim().ToLowerInvariant();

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
