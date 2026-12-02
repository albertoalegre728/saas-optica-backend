using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.CausasMovimiento;
using Optica.Application.Common.Exceptions;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class CausaMovimientoRepository : ICausaMovimientoRepository
{
    private readonly AppDbContext _contexto;

    public CausaMovimientoRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<CausaMovimiento>> ListarAsync(
        bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.CausasMovimiento.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(c => c.Activo == activo);
        }

        return await consulta.OrderBy(c => c.Descripcion).ThenBy(c => c.Id).ToListAsync(ct);
    }

    public async Task<CausaMovimiento?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.CausasMovimiento.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<bool> ExisteDescripcionAsync(
        string descripcion, int? excluirId = null, CancellationToken ct = default)
    {
        return await _contexto.CausasMovimiento.AnyAsync(
            c => c.Descripcion == descripcion &&
                 (excluirId == null || c.Id != excluirId), ct);
    }

    public async Task AgregarAsync(CausaMovimiento causa, CancellationToken ct = default)
    {
        await _contexto.CausasMovimiento.AddAsync(causa, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException(
                "Ya existe una causa con la misma descripción.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
