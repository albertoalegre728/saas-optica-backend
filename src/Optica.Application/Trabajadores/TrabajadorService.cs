using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones;
using Optica.Application.Trabajadores.DTOs;
using Optica.Application.Usuarios;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Trabajadores;

public class TrabajadorService
{
    private readonly ITrabajadorRepository _repositorio;
    private readonly IOrganizacionRepository _organizaciones;
    private readonly IUsuarioRepository _usuarios;

    public TrabajadorService(
        ITrabajadorRepository repositorio,
        IOrganizacionRepository organizaciones,
        IUsuarioRepository usuarios)
    {
        _repositorio = repositorio;
        _organizaciones = organizaciones;
        _usuarios = usuarios;
    }

    public async Task<IReadOnlyList<TrabajadorDto>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var trabajadores = await _repositorio.ListarAsync(organizacionId, activo, ct);

        return trabajadores.Select(AMapear).ToList();
    }

    public async Task<TrabajadorDto> ObtenerAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var trabajador = await ObtenerTrabajadorAsync(organizacionId, id, ct);

        return AMapear(trabajador);
    }

    public async Task<TrabajadorDto> CrearAsync(
        int organizacionId, CrearTrabajadorDto solicitud, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var tipoDocumento = solicitud.TipoDocumento
            ?? throw new ReglaDeDominioException("El tipo de documento es obligatorio.");
        var fechaIngreso = solicitud.FechaIngreso
            ?? throw new ReglaDeDominioException("La fecha de ingreso es obligatoria.");

        var numeroDocumento = Trabajador.NormalizarDocumento(tipoDocumento, solicitud.NumeroDocumento);

        await AsegurarDocumentoDisponibleAsync(organizacionId, tipoDocumento, numeroDocumento, null, ct);

        var trabajador = Trabajador.Crear(
            organizacionId,
            tipoDocumento,
            numeroDocumento,
            solicitud.Nombres,
            solicitud.ApellidoPaterno,
            solicitud.ApellidoMaterno,
            solicitud.FechaNacimiento,
            solicitud.Direccion,
            solicitud.Telefono,
            solicitud.Celular,
            solicitud.Email,
            solicitud.Cargo,
            solicitud.Sexo,
            fechaIngreso,
            DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(trabajador, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(trabajador);
    }

    public async Task<TrabajadorDto> EditarAsync(
        int organizacionId, int id, EditarTrabajadorDto solicitud, CancellationToken ct = default)
    {
        var trabajador = await ObtenerTrabajadorAsync(organizacionId, id, ct);

        var tipoDocumento = solicitud.TipoDocumento
            ?? throw new ReglaDeDominioException("El tipo de documento es obligatorio.");
        var fechaIngreso = solicitud.FechaIngreso
            ?? throw new ReglaDeDominioException("La fecha de ingreso es obligatoria.");

        var numeroDocumento = Trabajador.NormalizarDocumento(tipoDocumento, solicitud.NumeroDocumento);

        await AsegurarDocumentoDisponibleAsync(organizacionId, tipoDocumento, numeroDocumento, id, ct);

        trabajador.Editar(
            tipoDocumento,
            numeroDocumento,
            solicitud.Nombres,
            solicitud.ApellidoPaterno,
            solicitud.ApellidoMaterno,
            solicitud.FechaNacimiento,
            solicitud.Direccion,
            solicitud.Telefono,
            solicitud.Celular,
            solicitud.Email,
            solicitud.Cargo,
            solicitud.Sexo,
            fechaIngreso);

        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(trabajador);
    }

    public async Task DesactivarAsync(
        int organizacionId, int id, DateOnly? fechaCese, CancellationToken ct = default)
    {
        var trabajador = await ObtenerTrabajadorAsync(organizacionId, id, ct);
        trabajador.Desactivar(fechaCese ?? DateOnly.FromDateTime(DateTime.UtcNow));
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var trabajador = await ObtenerTrabajadorAsync(organizacionId, id, ct);
        trabajador.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task<TrabajadorDto> AsociarUsuarioAsync(
        int organizacionId, int id, int usuarioId, CancellationToken ct = default)
    {
        var trabajador = await ObtenerTrabajadorAsync(organizacionId, id, ct);

        var usuario = await _usuarios.ObtenerPorIdAsync(organizacionId, usuarioId, ct);

        if (usuario is null)
        {
            throw new NoEncontradoException($"No se encontró el usuario con id {usuarioId}.");
        }

        if (await _repositorio.ExisteUsuarioAsociadoAsync(organizacionId, usuarioId, trabajador.Id, ct))
        {
            throw new ConflictoException("El usuario ya está asociado a otro trabajador.");
        }

        trabajador.AsociarUsuario(usuarioId);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(trabajador);
    }

    public async Task DesasociarUsuarioAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var trabajador = await ObtenerTrabajadorAsync(organizacionId, id, ct);

        if (trabajador.UsuarioId is null)
        {
            throw new NoEncontradoException("El trabajador no tiene un usuario asociado.");
        }

        trabajador.DesasociarUsuario();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task AsegurarOrganizacionAsync(int organizacionId, CancellationToken ct)
    {
        var organizacion = await _organizaciones.ObtenerPorIdAsync(organizacionId, ct);

        if (organizacion is null)
        {
            throw new NoEncontradoException($"No se encontró la organización con id {organizacionId}.");
        }
    }

    private async Task<Trabajador> ObtenerTrabajadorAsync(int organizacionId, int id, CancellationToken ct)
    {
        var trabajador = await _repositorio.ObtenerPorIdAsync(organizacionId, id, ct);

        if (trabajador is null)
        {
            throw new NoEncontradoException($"No se encontró el trabajador con id {id}.");
        }

        return trabajador;
    }

    private async Task AsegurarDocumentoDisponibleAsync(
        int organizacionId, TipoDocumentoTrabajador tipoDocumento, string numeroDocumento,
        int? excluirId, CancellationToken ct)
    {
        if (await _repositorio.ExisteDocumentoAsync(organizacionId, tipoDocumento, numeroDocumento, excluirId, ct))
        {
            throw new ConflictoException(
                "Ya existe un trabajador con el mismo documento en la organización.");
        }
    }

    private static TrabajadorDto AMapear(Trabajador trabajador)
    {
        return new TrabajadorDto(
            trabajador.Id,
            trabajador.OrganizacionId,
            trabajador.TipoDocumento,
            trabajador.NumeroDocumento,
            trabajador.Nombres,
            trabajador.ApellidoPaterno,
            trabajador.ApellidoMaterno,
            trabajador.FechaNacimiento,
            trabajador.Direccion,
            trabajador.Telefono,
            trabajador.Celular,
            trabajador.Email,
            trabajador.Cargo,
            trabajador.Sexo,
            trabajador.FechaIngreso,
            trabajador.FechaCese,
            trabajador.UsuarioId,
            trabajador.Activo,
            trabajador.FechaCreacion);
    }
}
