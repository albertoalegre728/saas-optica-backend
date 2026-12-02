using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.UsuarioRoles;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class UsuarioRolRepository : IUsuarioRolRepository
{
    private readonly AppDbContext _contexto;

    public UsuarioRolRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<UsuarioRol?> ObtenerAsync(
        int organizacionId, int usuarioId, int rolId, CancellationToken ct = default)
    {
        return await _contexto.UsuarioRoles.FirstOrDefaultAsync(
            ur => ur.OrganizacionId == organizacionId &&
                  ur.UsuarioId == usuarioId &&
                  ur.RolId == rolId,
            ct);
    }

    public async Task<bool> ExisteAsync(
        int organizacionId, int usuarioId, int rolId, CancellationToken ct = default)
    {
        return await _contexto.UsuarioRoles.AnyAsync(
            ur => ur.OrganizacionId == organizacionId &&
                  ur.UsuarioId == usuarioId &&
                  ur.RolId == rolId,
            ct);
    }

    public async Task<IReadOnlyList<UsuarioRol>> ListarPorUsuarioAsync(
        int organizacionId, int usuarioId, CancellationToken ct = default)
    {
        return await _contexto.UsuarioRoles
            .AsNoTracking()
            .Where(ur => ur.OrganizacionId == organizacionId && ur.UsuarioId == usuarioId)
            .OrderBy(ur => ur.RolId)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<UsuarioRol>> ListarPorRolAsync(
        int organizacionId, int rolId, CancellationToken ct = default)
    {
        return await _contexto.UsuarioRoles
            .AsNoTracking()
            .Where(ur => ur.OrganizacionId == organizacionId && ur.RolId == rolId)
            .OrderBy(ur => ur.UsuarioId)
            .ToListAsync(ct);
    }

    public async Task AgregarAsync(UsuarioRol asignacion, CancellationToken ct = default)
    {
        await _contexto.UsuarioRoles.AddAsync(asignacion, ct);
    }

    public async Task EliminarAsync(UsuarioRol asignacion, CancellationToken ct = default)
    {
        _contexto.UsuarioRoles.Remove(asignacion);
        await Task.CompletedTask;
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("El usuario ya tiene asignado ese rol.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
