using System.Net.Mail;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Cliente
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public TipoCliente TipoCliente { get; private set; }

    public TipoDocumento TipoDocumento { get; private set; }

    public string NumeroDocumento { get; private set; } = string.Empty;

    public string? Nombres { get; private set; }

    public string? ApellidoPaterno { get; private set; }

    public string? ApellidoMaterno { get; private set; }

    public DateOnly? FechaNacimiento { get; private set; }

    public int? OcupacionId { get; private set; }

    public Sexo? Sexo { get; private set; }

    public string? RazonSocial { get; private set; }

    public string? Direccion { get; private set; }

    public string? Telefono { get; private set; }

    public string? Celular { get; private set; }

    public string? Email { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Cliente()
    {
    }

    private Cliente(
        int organizacionId,
        TipoCliente tipoCliente,
        TipoDocumento tipoDocumento,
        string numeroDocumento,
        string? nombres,
        string? apellidoPaterno,
        string? apellidoMaterno,
        DateOnly? fechaNacimiento,
        int? ocupacionId,
        Sexo? sexo,
        string? razonSocial,
        string? direccion,
        string? telefono,
        string? celular,
        string? email,
        DateTimeOffset fechaCreacion)
    {
        OrganizacionId = organizacionId;
        TipoCliente = tipoCliente;
        TipoDocumento = tipoDocumento;
        NumeroDocumento = numeroDocumento;
        Nombres = nombres;
        ApellidoPaterno = apellidoPaterno;
        ApellidoMaterno = apellidoMaterno;
        FechaNacimiento = fechaNacimiento;
        OcupacionId = ocupacionId;
        Sexo = sexo;
        RazonSocial = razonSocial;
        Direccion = direccion;
        Telefono = telefono;
        Celular = celular;
        Email = email;
        Activo = true;
        FechaCreacion = fechaCreacion;
    }

    public static Cliente Crear(
        int organizacionId,
        TipoCliente tipoCliente,
        TipoDocumento tipoDocumento,
        string numeroDocumento,
        string? nombres,
        string? apellidoPaterno,
        string? apellidoMaterno,
        DateOnly? fechaNacimiento,
        int? ocupacionId,
        Sexo? sexo,
        string? razonSocial,
        string? direccion,
        string? telefono,
        string? celular,
        string? email,
        DateTimeOffset fechaCreacion)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización del cliente es obligatoria.");
        }

        var campos = ResolverCampos(tipoCliente, tipoDocumento, numeroDocumento, nombres, apellidoPaterno,
            apellidoMaterno, fechaNacimiento, ocupacionId, sexo, razonSocial);

        return new Cliente(
            organizacionId,
            tipoCliente,
            tipoDocumento,
            campos.NumeroDocumento,
            campos.Nombres,
            campos.ApellidoPaterno,
            campos.ApellidoMaterno,
            campos.FechaNacimiento,
            campos.OcupacionId,
            campos.Sexo,
            campos.RazonSocial,
            NormalizarOpcional(direccion),
            NormalizarOpcional(telefono),
            NormalizarOpcional(celular),
            NormalizarEmail(email),
            fechaCreacion);
    }

    public void Editar(
        TipoCliente tipoCliente,
        TipoDocumento tipoDocumento,
        string numeroDocumento,
        string? nombres,
        string? apellidoPaterno,
        string? apellidoMaterno,
        DateOnly? fechaNacimiento,
        int? ocupacionId,
        Sexo? sexo,
        string? razonSocial,
        string? direccion,
        string? telefono,
        string? celular,
        string? email)
    {
        var campos = ResolverCampos(tipoCliente, tipoDocumento, numeroDocumento, nombres, apellidoPaterno,
            apellidoMaterno, fechaNacimiento, ocupacionId, sexo, razonSocial);

        TipoCliente = tipoCliente;
        TipoDocumento = tipoDocumento;
        NumeroDocumento = campos.NumeroDocumento;
        Nombres = campos.Nombres;
        ApellidoPaterno = campos.ApellidoPaterno;
        ApellidoMaterno = campos.ApellidoMaterno;
        FechaNacimiento = campos.FechaNacimiento;
        OcupacionId = campos.OcupacionId;
        Sexo = campos.Sexo;
        RazonSocial = campos.RazonSocial;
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

    public static string NormalizarNumeroDocumento(TipoDocumento tipoDocumento, string numeroDocumento)
    {
        if (string.IsNullOrWhiteSpace(numeroDocumento))
        {
            throw new ReglaDeDominioException("El número de documento es obligatorio.");
        }

        var normalizado = numeroDocumento.Trim();

        switch (tipoDocumento)
        {
            case TipoDocumento.DNI when normalizado.Length != 8 || !normalizado.All(char.IsAsciiDigit):
                throw new ReglaDeDominioException("El DNI debe contener exactamente 8 dígitos numéricos.");
            case TipoDocumento.RUC when normalizado.Length != 11 || !normalizado.All(char.IsAsciiDigit):
                throw new ReglaDeDominioException("El RUC debe contener exactamente 11 dígitos numéricos.");
        }

        return normalizado;
    }

    private static CamposCliente ResolverCampos(
        TipoCliente tipoCliente,
        TipoDocumento tipoDocumento,
        string numeroDocumento,
        string? nombres,
        string? apellidoPaterno,
        string? apellidoMaterno,
        DateOnly? fechaNacimiento,
        int? ocupacionId,
        Sexo? sexo,
        string? razonSocial)
    {
        ValidarCombinacion(tipoCliente, tipoDocumento);

        if (sexo is not null && !Enum.IsDefined(sexo.Value))
        {
            throw new ReglaDeDominioException("El sexo indicado no es válido.");
        }

        var numero = NormalizarNumeroDocumento(tipoDocumento, numeroDocumento);

        if (tipoCliente == TipoCliente.PERSONA_NATURAL)
        {
            return new CamposCliente(
                numero,
                NormalizarRequerido(nombres, "El nombre"),
                NormalizarRequerido(apellidoPaterno, "El apellido paterno"),
                NormalizarRequerido(apellidoMaterno, "El apellido materno"),
                fechaNacimiento,
                ocupacionId,
                sexo,
                null);
        }

        return new CamposCliente(
            numero,
            null,
            null,
            null,
            null,
            null,
            null,
            NormalizarRequerido(razonSocial, "La razón social"));
    }

    private static void ValidarCombinacion(TipoCliente tipoCliente, TipoDocumento tipoDocumento)
    {
        if (!Enum.IsDefined(tipoCliente))
        {
            throw new ReglaDeDominioException("El tipo de cliente es obligatorio.");
        }

        if (!Enum.IsDefined(tipoDocumento))
        {
            throw new ReglaDeDominioException("El tipo de documento es obligatorio.");
        }

        var valido = tipoCliente switch
        {
            TipoCliente.PERSONA_NATURAL => tipoDocumento is TipoDocumento.DNI or TipoDocumento.CARNET_EXTRANJERIA,
            TipoCliente.PERSONA_JURIDICA => tipoDocumento == TipoDocumento.RUC,
            _ => false
        };

        if (!valido)
        {
            throw new ReglaDeDominioException(
                "La combinación de tipo de cliente y tipo de documento no es válida.");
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

    private readonly record struct CamposCliente(
        string NumeroDocumento,
        string? Nombres,
        string? ApellidoPaterno,
        string? ApellidoMaterno,
        DateOnly? FechaNacimiento,
        int? OcupacionId,
        Sexo? Sexo,
        string? RazonSocial);
}
