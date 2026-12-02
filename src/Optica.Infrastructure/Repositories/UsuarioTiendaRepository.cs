using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.UsuarioTiendas;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class UsuarioTiendaRepository : IUsuarioTiendaRepository
{
    private readonly AppDbContext _contexto;

    public UsuarioTiendaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<UsuarioTienda?> ObtenerAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct = default)
    {
        return await _contexto.UsuarioTiendas.FirstOrDefaultAsync(
            ut => ut.OrganizacionId == organizacionId &&
                  ut.UsuarioId == usuarioId &&
                  ut.TiendaId == tiendaId,
            ct);
    }

    public async Task<bool> ExisteAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct = default)
    {
        return await _contexto.UsuarioTiendas.AnyAsync(
            ut => ut.OrganizacionId == organizacionId &&
                  ut.UsuarioId == usuarioId &&
                  ut.TiendaId == tiendaId,
            ct);
    }

    public async Task<IReadOnlyList<UsuarioTienda>> ListarPorUsuarioAsync(
        int organizacionId, int usuarioId, CancellationToken ct = default)
    {
        return await _contexto.UsuarioTiendas
            .AsNoTracking()
            .Where(ut => ut.OrganizacionId == organizacionId && ut.UsuarioId == usuarioId)
            .OrderBy(ut => ut.TiendaId)
            .ToListAsync(ct);
    }

    public async Task AgregarAsync(UsuarioTienda asignacion, CancellationToken ct = default)
    {
        await _contexto.UsuarioTiendas.AddAsync(asignacion, ct);
    }

    public async Task EliminarAsync(UsuarioTienda asignacion, CancellationToken ct = default)
    {
        _contexto.UsuarioTiendas.Remove(asignacion);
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
            throw new ConflictoException("El usuario ya tiene asignada esa tienda.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
