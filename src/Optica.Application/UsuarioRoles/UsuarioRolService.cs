using Optica.Application.Common.Exceptions;
using Optica.Application.Roles;
using Optica.Application.UsuarioRoles.DTOs;
using Optica.Application.Usuarios;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.UsuarioRoles;

public class UsuarioRolService
{
    private readonly IUsuarioRolRepository _asignaciones;
    private readonly IUsuarioRepository _usuarios;
    private readonly IRolRepository _roles;

    public UsuarioRolService(
        IUsuarioRolRepository asignaciones,
        IUsuarioRepository usuarios,
        IRolRepository roles)
    {
        _asignaciones = asignaciones;
        _usuarios = usuarios;
        _roles = roles;
    }

    public async Task<UsuarioRolDto> AsignarAsync(
        int organizacionId, int usuarioId, int rolId, CancellationToken ct = default)
    {
        var usuario = await _usuarios.ObtenerPorIdAsync(organizacionId, usuarioId, ct);

        if (usuario is null)
        {
            throw new NoEncontradoException($"No se encontró el usuario con id {usuarioId}.");
        }

        var rol = await _roles.ObtenerPorIdAsync(organizacionId, rolId, ct);

        if (rol is null)
        {
            throw new NoEncontradoException($"No se encontró el rol con id {rolId}.");
        }

        if (!usuario.Activo)
        {
            throw new ReglaDeDominioException("No se puede asignar un rol a un usuario inactivo.");
        }

        if (!rol.Activo)
        {
            throw new ReglaDeDominioException("No se puede asignar un rol inactivo.");
        }

        if (await _asignaciones.ExisteAsync(organizacionId, usuarioId, rolId, ct))
        {
            throw new ConflictoException("El usuario ya tiene asignado ese rol.");
        }

        var asignacion = UsuarioRol.Crear(organizacionId, usuarioId, rolId, DateTimeOffset.UtcNow);

        await _asignaciones.AgregarAsync(asignacion, ct);
        await _asignaciones.GuardarCambiosAsync(ct);

        return AMapear(asignacion);
    }

    public async Task<IReadOnlyList<UsuarioRolDto>> ListarRolesDeUsuarioAsync(
        int organizacionId, int usuarioId, bool incluirInactivos, CancellationToken ct = default)
    {
        var usuario = await _usuarios.ObtenerPorIdAsync(organizacionId, usuarioId, ct);

        if (usuario is null)
        {
            throw new NoEncontradoException($"No se encontró el usuario con id {usuarioId}.");
        }

        var asignaciones = await _asignaciones.ListarPorUsuarioAsync(organizacionId, usuarioId, ct);

        if (incluirInactivos)
        {
            return asignaciones.Select(AMapear).ToList();
        }

        if (!usuario.Activo)
        {
            return Array.Empty<UsuarioRolDto>();
        }

        var rolesActivos = (await _roles.ListarAsync(organizacionId, ct))
            .Where(r => r.Activo)
            .Select(r => r.Id)
            .ToHashSet();

        return asignaciones
            .Where(a => rolesActivos.Contains(a.RolId))
            .Select(AMapear)
            .ToList();
    }

    public async Task<IReadOnlyList<UsuarioRolDto>> ListarUsuariosDeRolAsync(
        int organizacionId, int rolId, CancellationToken ct = default)
    {
        var rol = await _roles.ObtenerPorIdAsync(organizacionId, rolId, ct);

        if (rol is null)
        {
            throw new NoEncontradoException($"No se encontró el rol con id {rolId}.");
        }

        var asignaciones = await _asignaciones.ListarPorRolAsync(organizacionId, rolId, ct);

        return asignaciones.Select(AMapear).ToList();
    }

    public async Task RetirarAsync(int organizacionId, int usuarioId, int rolId, CancellationToken ct = default)
    {
        var asignacion = await _asignaciones.ObtenerAsync(organizacionId, usuarioId, rolId, ct);

        if (asignacion is null)
        {
            throw new NoEncontradoException(
                $"No existe una asignación del rol {rolId} para el usuario {usuarioId}.");
        }

        await _asignaciones.EliminarAsync(asignacion, ct);
        await _asignaciones.GuardarCambiosAsync(ct);
    }

    private static UsuarioRolDto AMapear(UsuarioRol asignacion)
    {
        return new UsuarioRolDto(
            asignacion.Id,
            asignacion.UsuarioId,
            asignacion.RolId,
            asignacion.FechaCreacion);
    }
}
