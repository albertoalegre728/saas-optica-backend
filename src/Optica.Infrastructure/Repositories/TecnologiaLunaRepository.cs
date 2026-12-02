using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.TecnologiasLuna;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class TecnologiaLunaRepository : ITecnologiaLunaRepository
{
    private readonly AppDbContext _contexto;

    public TecnologiaLunaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<TecnologiaLuna>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.TecnologiasLuna.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(t => t.Activo == activo);
        }

        return await consulta.OrderBy(t => t.Nombre).ThenBy(t => t.Id).ToListAsync(ct);
    }

    public async Task<TecnologiaLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.TecnologiasLuna.FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.TecnologiasLuna.AnyAsync(
            t => t.Nombre.ToLower() == normalizado && (excluirId == null || t.Id != excluirId), ct);
    }

    public async Task AgregarAsync(TecnologiaLuna tecnologia, CancellationToken ct = default)
    {
        await _contexto.TecnologiasLuna.AddAsync(tecnologia, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe una tecnología con el mismo nombre.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
