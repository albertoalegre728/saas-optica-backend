using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.UbicacionesInventario;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class UbicacionInventarioRepository : IUbicacionInventarioRepository
{
    private readonly AppDbContext _contexto;

    public UbicacionInventarioRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<UbicacionInventario>> ListarAsync(
        int tiendaId, bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.UbicacionesInventario
            .AsNoTracking()
            .Where(u => u.TiendaId == tiendaId);

        if (activo is not null)
        {
            consulta = consulta.Where(u => u.Activo == activo);
        }

        return await consulta.OrderBy(u => u.Nombre).ThenBy(u => u.Id).ToListAsync(ct);
    }

    public async Task<UbicacionInventario?> ObtenerAsync(
        int tiendaId, int id, CancellationToken ct = default)
    {
        return await _contexto.UbicacionesInventario.FirstOrDefaultAsync(
            u => u.TiendaId == tiendaId && u.Id == id, ct);
    }

    public async Task<UbicacionInventario?> ObtenerPorIdAsync(
        int id, CancellationToken ct = default)
    {
        return await _contexto.UbicacionesInventario.FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(
        int tiendaId, string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        return await _contexto.UbicacionesInventario.AnyAsync(
            u => u.TiendaId == tiendaId &&
                 u.Nombre == nombre &&
                 (excluirId == null || u.Id != excluirId), ct);
    }

    public async Task AgregarAsync(UbicacionInventario ubicacion, CancellationToken ct = default)
    {
        await _contexto.UbicacionesInventario.AddAsync(ubicacion, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException(
                "Ya existe una ubicación con el mismo nombre en la tienda.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
