using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.MaterialesLuna;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class MaterialLunaRepository : IMaterialLunaRepository
{
    private readonly AppDbContext _contexto;

    public MaterialLunaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<MaterialLuna>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.MaterialesLuna.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(m => m.Activo == activo);
        }

        return await consulta.OrderBy(m => m.Nombre).ThenBy(m => m.Id).ToListAsync(ct);
    }

    public async Task<MaterialLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.MaterialesLuna.FirstOrDefaultAsync(m => m.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.MaterialesLuna.AnyAsync(
            m => m.Nombre.ToLower() == normalizado && (excluirId == null || m.Id != excluirId), ct);
    }

    public async Task AgregarAsync(MaterialLuna material, CancellationToken ct = default)
    {
        await _contexto.MaterialesLuna.AddAsync(material, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe un material con el mismo nombre.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
