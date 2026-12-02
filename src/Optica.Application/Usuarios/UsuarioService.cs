using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones;
using Optica.Application.PlatformUsers;
using Optica.Application.Usuarios.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Usuarios;

public class UsuarioService
{
    private readonly IUsuarioRepository _repositorio;
    private readonly IOrganizacionRepository _organizaciones;
    private readonly IPasswordHasher _passwordHasher;

    public UsuarioService(
        IUsuarioRepository repositorio,
        IOrganizacionRepository organizaciones,
        IPasswordHasher passwordHasher)
    {
        _repositorio = repositorio;
        _organizaciones = organizaciones;
        _passwordHasher = passwordHasher;
    }

    public async Task<IReadOnlyList<UsuarioDto>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var usuarios = await _repositorio.ListarAsync(organizacionId, activo, ct);

        return usuarios.Select(AMapear).ToList();
    }

    public async Task<UsuarioDto> ObtenerAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var usuario = await ObtenerUsuarioAsync(organizacionId, id, ct);

        return AMapear(usuario);
    }

    public async Task<UsuarioDto> CrearAsync(
        int organizacionId, CrearUsuarioDto solicitud, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var username = Usuario.NormalizarUsername(solicitud.Username);
        var email = Usuario.NormalizarEmail(solicitud.Email);

        if (await _repositorio.ExisteUsernameAsync(username, null, ct))
        {
            throw new ConflictoException($"Ya existe un usuario con el username '{username}'.");
        }

        if (await _repositorio.ExisteEmailAsync(organizacionId, email, null, ct))
        {
            throw new ConflictoException($"Ya existe un usuario con el correo '{email}' en la organización.");
        }

        if (string.IsNullOrWhiteSpace(solicitud.Password))
        {
            throw new ReglaDeDominioException("La contraseña es obligatoria.");
        }

        var passwordHash = _passwordHasher.Hashear(solicitud.Password);
        var usuario = Usuario.Crear(organizacionId, username, email, passwordHash, solicitud.Nombre, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(usuario, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(usuario);
    }

    public async Task<UsuarioDto> EditarAsync(
        int organizacionId, int id, EditarUsuarioDto solicitud, CancellationToken ct = default)
    {
        var usuario = await ObtenerUsuarioAsync(organizacionId, id, ct);

        var username = Usuario.NormalizarUsername(solicitud.Username);
        var email = Usuario.NormalizarEmail(solicitud.Email);

        if (await _repositorio.ExisteUsernameAsync(username, id, ct))
        {
            throw new ConflictoException($"Ya existe un usuario con el username '{username}'.");
        }

        if (await _repositorio.ExisteEmailAsync(organizacionId, email, id, ct))
        {
            throw new ConflictoException($"Ya existe un usuario con el correo '{email}' en la organización.");
        }

        usuario.Editar(username, email, solicitud.Nombre);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(usuario);
    }

    public async Task DesactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var usuario = await ObtenerUsuarioAsync(organizacionId, id, ct);
        usuario.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var usuario = await ObtenerUsuarioAsync(organizacionId, id, ct);
        usuario.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task CambiarPasswordAsync(
        int organizacionId, int id, CambiarPasswordDto solicitud, CancellationToken ct = default)
    {
        var usuario = await ObtenerUsuarioAsync(organizacionId, id, ct);

        if (string.IsNullOrWhiteSpace(solicitud.Password))
        {
            throw new ReglaDeDominioException("La contraseña es obligatoria.");
        }

        var passwordHash = _passwordHasher.Hashear(solicitud.Password);
        usuario.EstablecerPasswordHash(passwordHash);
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

    private async Task<Usuario> ObtenerUsuarioAsync(int organizacionId, int id, CancellationToken ct)
    {
        var usuario = await _repositorio.ObtenerPorIdAsync(organizacionId, id, ct);

        if (usuario is null)
        {
            throw new NoEncontradoException($"No se encontró el usuario con id {id}.");
        }

        return usuario;
    }

    private static UsuarioDto AMapear(Usuario usuario)
    {
        return new UsuarioDto(
            usuario.Id,
            usuario.OrganizacionId,
            usuario.Username,
            usuario.Email,
            usuario.Nombre,
            usuario.Activo,
            usuario.FechaCreacion);
    }
}
