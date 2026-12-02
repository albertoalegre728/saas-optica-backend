using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Proveedores;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class ProveedorRepository : IProveedorRepository
{
    private readonly AppDbContext _contexto;

    public ProveedorRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<Proveedor?> ObtenerPorRucAsync(string ruc, CancellationToken ct = default)
    {
        return await _contexto.Proveedores.FirstOrDefaultAsync(p => p.Ruc == ruc, ct);
    }

    public async Task<Proveedor?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.Proveedores.FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<IReadOnlyList<Proveedor>> ObtenerPorIdsAsync(
        IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        return await _contexto.Proveedores
            .AsNoTracking()
            .Where(p => ids.Contains(p.Id))
            .ToListAsync(ct);
    }

    public async Task<bool> ExisteRucAsync(string ruc, int? excluirId = null, CancellationToken ct = default)
    {
        return await _contexto.Proveedores.AnyAsync(
            p => p.Ruc == ruc && (excluirId == null || p.Id != excluirId), ct);
    }

    public async Task AgregarAsync(Proveedor proveedor, CancellationToken ct = default)
    {
        await _contexto.Proveedores.AddAsync(proveedor, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe un proveedor con el mismo RUC.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
