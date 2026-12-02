using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Tiendas;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class TiendaRepository : ITiendaRepository
{
    private readonly AppDbContext _contexto;

    public TiendaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Tienda>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.Tiendas
            .AsNoTracking()
            .Where(t => t.OrganizacionId == organizacionId);

        if (activo is not null)
        {
            consulta = consulta.Where(t => t.Activo == activo);
        }

        return await consulta.OrderBy(t => t.Nombre).ToListAsync(ct);
    }

    public async Task<Tienda?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.Tiendas.FirstOrDefaultAsync(
            t => t.Id == id && t.OrganizacionId == organizacionId, ct);
    }

    public async Task<bool> ExisteNombreAsync(
        int organizacionId, string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.Tiendas.AnyAsync(
            t => t.OrganizacionId == organizacionId &&
                 t.Nombre.ToLower() == normalizado &&
                 (excluirId == null || t.Id != excluirId),
            ct);
    }

    public async Task AgregarAsync(Tienda tienda, CancellationToken ct = default)
    {
        await _contexto.Tiendas.AddAsync(tienda, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe una tienda con el mismo nombre en la organización.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
