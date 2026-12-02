using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.SesionesCaja;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class SesionCajaRepository : ISesionCajaRepository
{
    private readonly AppDbContext _contexto;

    public SesionCajaRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<bool> ExisteAbiertaAsync(
        int tiendaId, CancellationToken ct = default)
    {
        return await _contexto.SesionCajas.AnyAsync(
            s => s.TiendaId == tiendaId && s.FechaCierre == null, ct);
    }

    public async Task<SesionCaja?> ObtenerAbiertaPorTiendaAsync(
        int organizacionId, int tiendaId, CancellationToken ct = default)
    {
        return await _contexto.SesionCajas.FirstOrDefaultAsync(s =>
            s.TiendaId == tiendaId &&
            s.FechaCierre == null &&
            _contexto.Tiendas.Any(t =>
                t.Id == s.TiendaId && t.OrganizacionId == organizacionId), ct);
    }

    public async Task<SesionCajaConDetalles?> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        var sesion = await _contexto.SesionCajas
            .AsNoTracking()
            .FirstOrDefaultAsync(s =>
                s.Id == id &&
                _contexto.Tiendas.Any(t =>
                    t.Id == s.TiendaId && t.OrganizacionId == organizacionId), ct);

        if (sesion is null)
        {
            return null;
        }

        var detalles = await _contexto.CierreCajaDetalles
            .AsNoTracking()
            .Where(d => d.SesionCajaId == sesion.Id)
            .OrderBy(d => d.Id)
            .ToListAsync(ct);

        return new SesionCajaConDetalles(sesion, detalles);
    }

    public async Task<IReadOnlyList<SesionCajaConDetalles>> ListarAsync(
        int organizacionId,
        IReadOnlyCollection<int> tiendaIds,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        bool? abierta,
        CancellationToken ct = default)
    {
        if (tiendaIds.Count == 0)
        {
            return Array.Empty<SesionCajaConDetalles>();
        }

        var consulta = _contexto.SesionCajas
            .AsNoTracking()
            .Where(s => tiendaIds.Contains(s.TiendaId))
            .Where(s => _contexto.Tiendas.Any(t =>
                t.Id == s.TiendaId && t.OrganizacionId == organizacionId));

        if (desde is not null)
        {
            consulta = consulta.Where(s => s.FechaApertura >= desde);
        }

        if (hasta is not null)
        {
            consulta = consulta.Where(s => s.FechaApertura <= hasta);
        }

        if (abierta is not null)
        {
            consulta = abierta.Value
                ? consulta.Where(s => s.FechaCierre == null)
                : consulta.Where(s => s.FechaCierre != null);
        }

        var sesiones = await consulta
            .OrderByDescending(s => s.FechaApertura)
            .ThenByDescending(s => s.Id)
            .ToListAsync(ct);

        if (sesiones.Count == 0)
        {
            return Array.Empty<SesionCajaConDetalles>();
        }

        var ids = sesiones.Select(s => s.Id).ToArray();
        var detalles = await _contexto.CierreCajaDetalles
            .AsNoTracking()
            .Where(d => ids.Contains(d.SesionCajaId))
            .OrderBy(d => d.Id)
            .ToListAsync(ct);

        return sesiones
            .Select(s => new SesionCajaConDetalles(
                s, detalles.Where(d => d.SesionCajaId == s.Id).ToList()))
            .ToList();
    }

    public async Task AgregarAsync(SesionCaja sesion, CancellationToken ct = default)
    {
        await _contexto.SesionCajas.AddAsync(sesion, ct);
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
                "Ya existe una sesión de caja abierta para la tienda.");
        }
        catch (DbUpdateException ex) when (EsViolacionDeClaveForanea(ex))
        {
            throw new ReglaDeDominioException(
                "Una referencia de la sesión de caja ya no es válida.");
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
