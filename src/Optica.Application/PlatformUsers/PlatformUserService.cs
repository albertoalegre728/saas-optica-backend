using Optica.Application.Common.Exceptions;
using Optica.Application.PlatformUsers.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.PlatformUsers;

public class PlatformUserService
{
    private readonly IPlatformUserRepository _repositorio;
    private readonly IPasswordHasher _passwordHasher;

    public PlatformUserService(IPlatformUserRepository repositorio, IPasswordHasher passwordHasher)
    {
        _repositorio = repositorio;
        _passwordHasher = passwordHasher;
    }

    public async Task<IReadOnlyList<PlatformUserDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var usuarios = await _repositorio.ListarAsync(activo, ct);

        return usuarios.Select(AMapear).ToList();
    }

    public async Task<PlatformUserDto> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        var usuario = await ObtenerUsuarioAsync(id, ct);

        return AMapear(usuario);
    }

    public async Task<PlatformUserDto> CrearAsync(CrearPlatformUserDto solicitud, CancellationToken ct = default)
    {
        var username = PlatformUser.NormalizarUsername(solicitud.Username);
        var email = PlatformUser.NormalizarEmail(solicitud.Email);
        var nombre = PlatformUser.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteUsernameAsync(username, null, ct))
        {
            throw new ConflictoException($"Ya existe un usuario de plataforma con el nombre de usuario '{username}'.");
        }

        if (await _repositorio.ExisteEmailAsync(email, null, ct))
        {
            throw new ConflictoException($"Ya existe un usuario de plataforma con el correo '{email}'.");
        }

        if (string.IsNullOrWhiteSpace(solicitud.Password))
        {
            throw new ReglaDeDominioException("La contraseña es obligatoria.");
        }

        var passwordHash = _passwordHasher.Hashear(solicitud.Password);
        var usuario = PlatformUser.Crear(username, email, passwordHash, nombre, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(usuario, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(usuario);
    }

    public async Task<PlatformUserDto> EditarAsync(int id, EditarPlatformUserDto solicitud, CancellationToken ct = default)
    {
        var usuario = await ObtenerUsuarioAsync(id, ct);
        var username = PlatformUser.NormalizarUsername(solicitud.Username);
        var email = PlatformUser.NormalizarEmail(solicitud.Email);
        var nombre = PlatformUser.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteUsernameAsync(username, id, ct))
        {
            throw new ConflictoException($"Ya existe un usuario de plataforma con el nombre de usuario '{username}'.");
        }

        if (await _repositorio.ExisteEmailAsync(email, id, ct))
        {
            throw new ConflictoException($"Ya existe un usuario de plataforma con el correo '{email}'.");
        }

        usuario.EditarDatos(username, email, nombre);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(usuario);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var usuario = await ObtenerUsuarioAsync(id, ct);
        usuario.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var usuario = await ObtenerUsuarioAsync(id, ct);
        usuario.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<PlatformUser> ObtenerUsuarioAsync(int id, CancellationToken ct)
    {
        var usuario = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (usuario is null)
        {
            throw new NoEncontradoException($"No se encontró el usuario de plataforma con id {id}.");
        }

        return usuario;
    }

    private static PlatformUserDto AMapear(PlatformUser usuario)
    {
        return new PlatformUserDto(
            usuario.Id,
            usuario.Username,
            usuario.Email,
            usuario.Nombre,
            usuario.Activo,
            usuario.FechaCreacion);
    }
}
