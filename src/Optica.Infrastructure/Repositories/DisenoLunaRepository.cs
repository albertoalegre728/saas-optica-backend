using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.DisenosLuna;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class DisenoLunaRepository : IDisenoLunaRepository
{
    private readonly AppDbContext _contexto;

    public DisenoLunaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<DisenoLuna>> ListarAsync(CancellationToken ct = default)
    {
        return await _contexto.DisenosLuna
            .AsNoTracking()
            .OrderBy(d => d.Nombre)
            .ThenBy(d => d.Id)
            .ToListAsync(ct);
    }

    public async Task<DisenoLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.DisenosLuna.FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(
        string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.DisenosLuna.AnyAsync(
            d => d.Nombre.ToLower() == normalizado && (excluirId == null || d.Id != excluirId), ct);
    }

    public async Task AgregarAsync(DisenoLuna diseno, CancellationToken ct = default)
    {
        await _contexto.DisenosLuna.AddAsync(diseno, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe un diseño de luna con el mismo nombre.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
