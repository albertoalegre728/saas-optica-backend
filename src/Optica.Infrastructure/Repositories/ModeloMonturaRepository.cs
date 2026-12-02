using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.ModelosMontura;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class ModeloMonturaRepository : IModeloMonturaRepository
{
    private readonly AppDbContext _contexto;

    public ModeloMonturaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<ModeloMontura>> ListarAsync(
        bool? activo, int? marcaId, CancellationToken ct = default)
    {
        var consulta = _contexto.ModelosMontura.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(m => m.Activo == activo);
        }

        if (marcaId is not null)
        {
            consulta = consulta.Where(m => m.MarcaId == marcaId);
        }

        return await consulta.OrderBy(m => m.Nombre).ThenBy(m => m.Id).ToListAsync(ct);
    }

    public async Task<ModeloMontura?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.ModelosMontura.FirstOrDefaultAsync(m => m.Id == id, ct);
    }

    public async Task<bool> ExisteNombreEnMarcaAsync(
        string nombre, int marcaId, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.ModelosMontura.AnyAsync(
            m => m.MarcaId == marcaId
                && m.Nombre.ToLower() == normalizado
                && (excluirId == null || m.Id != excluirId), ct);
    }

    public async Task AgregarAsync(ModeloMontura modelo, CancellationToken ct = default)
    {
        await _contexto.ModelosMontura.AddAsync(modelo, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe un modelo con el mismo nombre en la marca.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
