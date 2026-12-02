using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.TrabajadorTiendas;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class TrabajadorTiendaRepository : ITrabajadorTiendaRepository
{
    private readonly AppDbContext _contexto;

    public TrabajadorTiendaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<TrabajadorTienda>> ListarPorTrabajadorAsync(
        int organizacionId, int trabajadorId, bool incluirHistoricos, CancellationToken ct = default)
    {
        var consulta = _contexto.TrabajadorTiendas
            .AsNoTracking()
            .Where(tt => tt.OrganizacionId == organizacionId && tt.TrabajadorId == trabajadorId);

        if (!incluirHistoricos)
        {
            consulta = consulta.Where(tt => tt.Activo);
        }

        return await consulta.OrderBy(tt => tt.Id).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<TrabajadorTienda>> ListarPorTiendaAsync(
        int organizacionId, int tiendaId, bool incluirHistoricos, CancellationToken ct = default)
    {
        var consulta = _contexto.TrabajadorTiendas
            .AsNoTracking()
            .Where(tt => tt.OrganizacionId == organizacionId && tt.TiendaId == tiendaId);

        if (!incluirHistoricos)
        {
            consulta = consulta.Where(tt => tt.Activo);
        }

        return await consulta.OrderBy(tt => tt.Id).ToListAsync(ct);
    }

    public async Task<TrabajadorTienda?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.TrabajadorTiendas.FirstOrDefaultAsync(
            tt => tt.Id == id && tt.OrganizacionId == organizacionId, ct);
    }

    public async Task<bool> ExisteActivaAsync(
        int organizacionId, int trabajadorId, int tiendaId, int? excluirId = null, CancellationToken ct = default)
    {
        return await _contexto.TrabajadorTiendas.AnyAsync(
            tt => tt.OrganizacionId == organizacionId &&
                  tt.TrabajadorId == trabajadorId &&
                  tt.TiendaId == tiendaId &&
                  tt.Activo &&
                  (excluirId == null || tt.Id != excluirId),
            ct);
    }

    public async Task AgregarAsync(TrabajadorTienda asignacion, CancellationToken ct = default)
    {
        await _contexto.TrabajadorTiendas.AddAsync(asignacion, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe una asignación activa del trabajador hacia esa tienda.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
