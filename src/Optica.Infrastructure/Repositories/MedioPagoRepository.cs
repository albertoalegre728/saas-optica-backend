using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.MediosPago;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class MedioPagoRepository : IMedioPagoRepository
{
    private readonly AppDbContext _contexto;

    public MedioPagoRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<MedioPago>> ListarAsync(
        bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.MediosPago.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(m => m.Activo == activo);
        }

        return await consulta.OrderBy(m => m.Nombre).ThenBy(m => m.Id).ToListAsync(ct);
    }

    public async Task<MedioPago?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.MediosPago.FirstOrDefaultAsync(m => m.Id == id, ct);
    }

    public async Task<bool> ExisteNombreAsync(
        string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.ToLowerInvariant();

        return await _contexto.MediosPago.AnyAsync(
            m => m.Nombre.ToLower() == normalizado &&
                 (excluirId == null || m.Id != excluirId), ct);
    }

    public async Task AgregarAsync(MedioPago medio, CancellationToken ct = default)
    {
        await _contexto.MediosPago.AddAsync(medio, ct);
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
                "Ya existe un medio de pago con el mismo nombre.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
