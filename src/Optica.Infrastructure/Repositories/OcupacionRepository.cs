using Microsoft.EntityFrameworkCore;
using Optica.Application.Ocupaciones;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class OcupacionRepository : IOcupacionRepository
{
    private readonly AppDbContext _contexto;

    public OcupacionRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Ocupacion>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.Ocupaciones.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(o => o.Activo == activo);
        }

        return await consulta.OrderBy(o => o.Nombre).ToListAsync(ct);
    }

    public async Task<Ocupacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.Ocupaciones.FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.Ocupaciones.AnyAsync(
            o => o.Nombre.ToLower() == normalizado &&
                 (excluirId == null || o.Id != excluirId),
            ct);
    }

    public async Task AgregarAsync(Ocupacion ocupacion, CancellationToken ct = default)
    {
        await _contexto.Ocupaciones.AddAsync(ocupacion, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        await _contexto.SaveChangesAsync(ct);
    }
}
