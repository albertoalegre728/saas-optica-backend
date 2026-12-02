using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.MarcasMontura;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class MarcaMonturaRepository : IMarcaMonturaRepository
{
    private readonly AppDbContext _contexto;

    public MarcaMonturaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<MarcaMontura>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.MarcasMontura.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(m => m.Activo == activo);
        }

        return await consulta.OrderBy(m => m.Nombre).ThenBy(m => m.Id).ToListAsync(ct);
    }

    public async Task<MarcaMontura?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.MarcasMontura.FirstOrDefaultAsync(m => m.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.MarcasMontura.AnyAsync(
            m => m.Nombre.ToLower() == normalizado && (excluirId == null || m.Id != excluirId), ct);
    }

    public async Task AgregarAsync(MarcaMontura marca, CancellationToken ct = default)
    {
        await _contexto.MarcasMontura.AddAsync(marca, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe una marca con el mismo nombre.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
