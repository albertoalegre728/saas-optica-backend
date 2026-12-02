using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Movimientos;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class MovimientoRepository : IMovimientoRepository
{
    private readonly AppDbContext _contexto;

    public MovimientoRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<MovimientoConDetalles?> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        var movimiento = await _contexto.Movimientos
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.OrganizacionId == organizacionId && m.Id == id, ct);

        if (movimiento is null)
        {
            return null;
        }

        var detalles = await _contexto.MovimientoDetalles
            .AsNoTracking()
            .Where(d => d.MovimientoId == id)
            .OrderBy(d => d.Id)
            .ToListAsync(ct);

        return new MovimientoConDetalles(movimiento, detalles);
    }

    public async Task<IReadOnlyList<MovimientoConDetalles>> ListarAsync(
        int organizacionId,
        int? productoId,
        int? ubicacionId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        CancellationToken ct = default)
    {
        var consulta = _contexto.Movimientos
            .AsNoTracking()
            .Where(m => m.OrganizacionId == organizacionId);

        if (desde is not null)
        {
            consulta = consulta.Where(m => m.FechaHora >= desde);
        }

        if (hasta is not null)
        {
            consulta = consulta.Where(m => m.FechaHora <= hasta);
        }

        if (productoId is not null)
        {
            consulta = consulta.Where(m => _contexto.MovimientoDetalles.Any(
                d => d.MovimientoId == m.Id && d.ProductoId == productoId));
        }

        if (ubicacionId is not null)
        {
            consulta = consulta.Where(m => _contexto.MovimientoDetalles.Any(
                d => d.MovimientoId == m.Id && d.UbicacionId == ubicacionId));
        }

        var movimientos = await consulta
            .OrderByDescending(m => m.FechaHora)
            .ThenByDescending(m => m.Id)
            .ToListAsync(ct);

        if (movimientos.Count == 0)
        {
            return Array.Empty<MovimientoConDetalles>();
        }

        var ids = movimientos.Select(m => m.Id).ToArray();
        var detalles = await _contexto.MovimientoDetalles
            .AsNoTracking()
            .Where(d => ids.Contains(d.MovimientoId))
            .OrderBy(d => d.Id)
            .ToListAsync(ct);

        return movimientos
            .Select(m => new MovimientoConDetalles(
                m, detalles.Where(d => d.MovimientoId == m.Id).ToList()))
            .ToList();
    }

    public async Task AgregarMovimientoAsync(
        Movimiento movimiento, CancellationToken ct = default)
    {
        await _contexto.Movimientos.AddAsync(movimiento, ct);
    }

    public async Task AgregarDetalleAsync(
        MovimientoDetalle detalle, CancellationToken ct = default)
    {
        await _contexto.MovimientoDetalles.AddAsync(detalle, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeClaveForanea(ex))
        {
            throw new ReglaDeDominioException(
                "Una referencia del movimiento ya no es válida.");
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException(
                "El movimiento entra en conflicto con un registro existente.");
        }
    }

    private static bool EsViolacionDeClaveForanea(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23503" };
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
