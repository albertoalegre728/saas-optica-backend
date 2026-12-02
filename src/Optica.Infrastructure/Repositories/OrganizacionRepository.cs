using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class OrganizacionRepository : IOrganizacionRepository
{
    private readonly AppDbContext _contexto;

    public OrganizacionRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Organizacion>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.Organizaciones.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(o => o.Activo == activo);
        }

        return await consulta.OrderBy(o => o.RazonSocial).ToListAsync(ct);
    }

    public async Task<Organizacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.Organizaciones.FirstOrDefaultAsync(o => o.Id == id, ct);
    }

    public async Task<bool> ExisteRucAsync(string ruc, int? excluirId = null, CancellationToken ct = default)
    {
        return await _contexto.Organizaciones.AnyAsync(
            o => o.Ruc == ruc &&
                 (excluirId == null || o.Id != excluirId),
            ct);
    }

    public async Task AgregarAsync(Organizacion organizacion, CancellationToken ct = default)
    {
        await _contexto.Organizaciones.AddAsync(organizacion, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("Ya existe una organización con el RUC indicado.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
