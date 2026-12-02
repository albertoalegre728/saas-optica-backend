using Microsoft.EntityFrameworkCore;
using Optica.Application.Common.Exceptions;
using Optica.Application.Movimientos;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class InventarioRepository : IInventarioRepository
{
    private readonly AppDbContext _contexto;

    public InventarioRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task AsegurarFilaAsync(
        int organizacionId, int productoId, int ubicacionId, CancellationToken ct = default)
    {
        _ = await _contexto.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO inventario (organizacion_id, producto_id, ubicacion_id, cantidad)
            VALUES ({organizacionId}, {productoId}, {ubicacionId}, 0)
            ON CONFLICT (ubicacion_id, producto_id) DO NOTHING
            """, ct);
    }

    public async Task AplicarDeltaAsync(
        int organizacionId,
        int productoId,
        int ubicacionId,
        int delta,
        CancellationToken ct = default)
    {
        var afectadas = await _contexto.Inventarios
            .Where(i => i.OrganizacionId == organizacionId &&
                        i.ProductoId == productoId &&
                        i.UbicacionId == ubicacionId)
            .Where(i => i.Cantidad + delta >= 0)
            .ExecuteUpdateAsync(
                setter => setter.SetProperty(i => i.Cantidad, i => i.Cantidad + delta), ct);

        if (afectadas == 0)
        {
            throw new ConflictoException(
                "Stock insuficiente para completar la operación de inventario.");
        }
    }
}
