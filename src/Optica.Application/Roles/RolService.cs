using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones;
using Optica.Application.Roles.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.Roles;

public class RolService
{
    private readonly IRolRepository _repositorio;
    private readonly IOrganizacionRepository _organizaciones;

    public RolService(IRolRepository repositorio, IOrganizacionRepository organizaciones)
    {
        _repositorio = repositorio;
        _organizaciones = organizaciones;
    }

    public async Task<IReadOnlyList<RolDto>> ListarAsync(int organizacionId, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var roles = await _repositorio.ListarAsync(organizacionId, ct);

        return roles.Select(AMapear).ToList();
    }

    public async Task<RolDto> ObtenerAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var rol = await ObtenerRolAsync(organizacionId, id, ct);

        return AMapear(rol);
    }

    public async Task<RolDto> CrearAsync(
        int organizacionId, CrearRolDto solicitud, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var nombre = Rol.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(organizacionId, nombre, null, ct))
        {
            throw new ConflictoException(
                $"Ya existe un rol con el nombre '{nombre}' en la organización.");
        }

        var rol = Rol.Crear(organizacionId, nombre, solicitud.Descripcion, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(rol, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(rol);
    }

    public async Task<RolDto> EditarAsync(
        int organizacionId, int id, EditarRolDto solicitud, CancellationToken ct = default)
    {
        var rol = await ObtenerRolAsync(organizacionId, id, ct);
        var nombre = Rol.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(organizacionId, nombre, id, ct))
        {
            throw new ConflictoException(
                $"Ya existe un rol con el nombre '{nombre}' en la organización.");
        }

        rol.Editar(nombre, solicitud.Descripcion);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(rol);
    }

    public async Task DesactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var rol = await ObtenerRolAsync(organizacionId, id, ct);
        rol.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var rol = await ObtenerRolAsync(organizacionId, id, ct);
        rol.Activar();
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

    private async Task<Rol> ObtenerRolAsync(int organizacionId, int id, CancellationToken ct)
    {
        var rol = await _repositorio.ObtenerPorIdAsync(organizacionId, id, ct);

        if (rol is null)
        {
            throw new NoEncontradoException($"No se encontró el rol con id {id}.");
        }

        return rol;
    }

    private static RolDto AMapear(Rol rol)
    {
        return new RolDto(
            rol.Id,
            rol.OrganizacionId,
            rol.Nombre,
            rol.Descripcion,
            rol.Activo,
            rol.FechaCreacion);
    }
}
