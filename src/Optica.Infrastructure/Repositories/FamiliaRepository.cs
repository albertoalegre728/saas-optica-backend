using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Familias;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class FamiliaRepository : IFamiliaRepository
{
    private readonly AppDbContext _contexto;

    public FamiliaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Familia>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.Familias.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(f => f.Activo == activo);
        }

        return await consulta.OrderBy(f => f.Nombre).ThenBy(f => f.Id).ToListAsync(ct);
    }

    public async Task<Familia?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.Familias.FirstOrDefaultAsync(f => f.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.Familias.AnyAsync(
            f => f.Nombre.ToLower() == normalizado && (excluirId == null || f.Id != excluirId), ct);
    }

    public async Task AgregarAsync(Familia familia, CancellationToken ct = default)
    {
        await _contexto.Familias.AddAsync(familia, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe una familia con el mismo nombre.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
