using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Roles;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class RolRepository : IRolRepository
{
    private readonly AppDbContext _contexto;

    public RolRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Rol>> ListarAsync(int organizacionId, CancellationToken ct = default)
    {
        return await _contexto.Roles
            .AsNoTracking()
            .Where(r => r.OrganizacionId == organizacionId)
            .OrderBy(r => r.Nombre)
            .ToListAsync(ct);
    }

    public async Task<Rol?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.Roles.FirstOrDefaultAsync(
            r => r.Id == id && r.OrganizacionId == organizacionId, ct);
    }

    public async Task<bool> ExisteNombreAsync(
        int organizacionId, string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.Roles.AnyAsync(
            r => r.OrganizacionId == organizacionId &&
                 r.Nombre.ToLower() == normalizado &&
                 (excluirId == null || r.Id != excluirId),
            ct);
    }

    public async Task AgregarAsync(Rol rol, CancellationToken ct = default)
    {
        await _contexto.Roles.AddAsync(rol, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe un rol con el mismo nombre en la organización.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
