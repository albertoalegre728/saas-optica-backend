using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.DisenosMontura;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class DisenoMonturaRepository : IDisenoMonturaRepository
{
    private readonly AppDbContext _contexto;

    public DisenoMonturaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<DisenoMontura>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.DisenosMontura.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(d => d.Activo == activo);
        }

        return await consulta.OrderBy(d => d.Descripcion).ThenBy(d => d.Id).ToListAsync(ct);
    }

    public async Task<DisenoMontura?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.DisenosMontura.FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public async Task<bool> ExisteDescripcionAsync(
        string descripcion, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizada = descripcion.ToLowerInvariant();

        return await _contexto.DisenosMontura.AnyAsync(
            d => d.Descripcion.ToLower() == normalizada && (excluirId == null || d.Id != excluirId), ct);
    }

    public async Task AgregarAsync(DisenoMontura diseno, CancellationToken ct = default)
    {
        await _contexto.DisenosMontura.AddAsync(diseno, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe un diseño con la misma descripción.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
