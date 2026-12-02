using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Ventas;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class VentaRepository : IVentaRepository
{
    private readonly AppDbContext _contexto;

    public VentaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<VentaConDetalles?> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        var venta = await _contexto.Ventas
            .AsNoTracking()
            .FirstOrDefaultAsync(v =>
                v.Id == id &&
                _contexto.Tiendas.Any(t =>
                    t.Id == v.TiendaId && t.OrganizacionId == organizacionId), ct);

        if (venta is null)
        {
            return null;
        }

        var detalles = await _contexto.DetalleVentas
            .AsNoTracking()
            .Where(d => d.VentaId == id)
            .OrderBy(d => d.Id)
            .ToListAsync(ct);

        return new VentaConDetalles(venta, detalles);
    }

    public async Task<Venta?> ObtenerEntidadAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.Ventas
            .FirstOrDefaultAsync(v =>
                v.Id == id &&
                _contexto.Tiendas.Any(t =>
                    t.Id == v.TiendaId && t.OrganizacionId == organizacionId), ct);
    }

    public async Task<IReadOnlyList<VentaConDetalles>> ListarAsync(
        int organizacionId,
        IReadOnlyCollection<int> tiendaIds,
        int? clienteId,
        int? trabajadorId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        EstadoOrden? estadoOrden,
        bool? activo,
        CancellationToken ct = default)
    {
        if (tiendaIds.Count == 0)
        {
            return Array.Empty<VentaConDetalles>();
        }

        var consulta = _contexto.Ventas
            .AsNoTracking()
            .Where(v => tiendaIds.Contains(v.TiendaId))
            .Where(v => _contexto.Tiendas.Any(t =>
                t.Id == v.TiendaId && t.OrganizacionId == organizacionId));

        if (clienteId is not null)
        {
            consulta = consulta.Where(v => v.ClienteId == clienteId);
        }

        if (trabajadorId is not null)
        {
            consulta = consulta.Where(v => v.TrabajadorId == trabajadorId);
        }

        if (desde is not null)
        {
            consulta = consulta.Where(v => v.Fecha >= desde);
        }

        if (hasta is not null)
        {
            consulta = consulta.Where(v => v.Fecha <= hasta);
        }

        if (estadoOrden is not null)
        {
            consulta = consulta.Where(v => v.EstadoOrden == estadoOrden);
        }

        if (activo is not null)
        {
            consulta = consulta.Where(v => v.Activo == activo);
        }

        var ventas = await consulta
            .OrderByDescending(v => v.Fecha)
            .ThenByDescending(v => v.Id)
            .ToListAsync(ct);

        if (ventas.Count == 0)
        {
            return Array.Empty<VentaConDetalles>();
        }

        var ids = ventas.Select(v => v.Id).ToArray();
        var detalles = await _contexto.DetalleVentas
            .AsNoTracking()
            .Where(d => ids.Contains(d.VentaId))
            .OrderBy(d => d.Id)
            .ToListAsync(ct);

        return ventas
            .Select(v => new VentaConDetalles(
                v, detalles.Where(d => d.VentaId == v.Id).ToList()))
            .ToList();
    }

    public async Task AgregarVentaAsync(Venta venta, CancellationToken ct = default)
    {
        await _contexto.Ventas.AddAsync(venta, ct);
    }

    public async Task AgregarDetalleAsync(
        DetalleVenta detalle, CancellationToken ct = default)
    {
        await _contexto.DetalleVentas.AddAsync(detalle, ct);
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
                "La numeración de la venta ya existe para la tienda.");
        }
        catch (DbUpdateException ex) when (EsViolacionDeClaveForanea(ex))
        {
            throw new ReglaDeDominioException(
                "Una referencia de la venta ya no es válida.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }

    private static bool EsViolacionDeClaveForanea(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23503" };
    }
}
