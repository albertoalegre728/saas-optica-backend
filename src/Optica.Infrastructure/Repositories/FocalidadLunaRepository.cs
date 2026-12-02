using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.FocalidadesLuna;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class FocalidadLunaRepository : IFocalidadLunaRepository
{
    private readonly AppDbContext _contexto;

    public FocalidadLunaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<FocalidadLuna>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.FocalidadesLuna.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(f => f.Activo == activo);
        }

        return await consulta.OrderBy(f => f.Nombre).ThenBy(f => f.Id).ToListAsync(ct);
    }

    public async Task<FocalidadLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.FocalidadesLuna.FirstOrDefaultAsync(f => f.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.FocalidadesLuna.AnyAsync(
            f => f.Nombre.ToLower() == normalizado && (excluirId == null || f.Id != excluirId), ct);
    }

    public async Task AgregarAsync(FocalidadLuna focalidad, CancellationToken ct = default)
    {
        await _contexto.FocalidadesLuna.AddAsync(focalidad, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe una focalidad con el mismo nombre.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
