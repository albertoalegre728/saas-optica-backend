using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.IndicesRefraccion;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class IndiceRefraccionRepository : IIndiceRefraccionRepository
{
    private readonly AppDbContext _contexto;

    public IndiceRefraccionRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<IndiceRefraccion>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.IndicesRefraccion.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(i => i.Activo == activo);
        }

        return await consulta.OrderBy(i => i.Nombre).ThenBy(i => i.Id).ToListAsync(ct);
    }

    public async Task<IndiceRefraccion?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.IndicesRefraccion.FirstOrDefaultAsync(i => i.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.IndicesRefraccion.AnyAsync(
            i => i.Nombre.ToLower() == normalizado && (excluirId == null || i.Id != excluirId), ct);
    }

    public async Task AgregarAsync(IndiceRefraccion indice, CancellationToken ct = default)
    {
        await _contexto.IndicesRefraccion.AddAsync(indice, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe un índice de refracción con el mismo nombre.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
