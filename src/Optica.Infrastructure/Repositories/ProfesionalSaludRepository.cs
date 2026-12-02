using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.ProfesionalesSalud;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class ProfesionalSaludRepository : IProfesionalSaludRepository
{
    private readonly AppDbContext _contexto;

    public ProfesionalSaludRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<ProfesionalSalud>> ListarAsync(
        int organizacionId, bool incluirInactivos, CancellationToken ct = default)
    {
        var consulta = _contexto.ProfesionalesSalud
            .AsNoTracking()
            .Where(p => p.OrganizacionId == organizacionId);

        if (!incluirInactivos)
        {
            consulta = consulta.Where(p => p.Activo);
        }

        return await consulta.OrderBy(p => p.Id).ToListAsync(ct);
    }

    public async Task<ProfesionalSalud?> ObtenerPorIdAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.ProfesionalesSalud.FirstOrDefaultAsync(
            p => p.Id == id && p.OrganizacionId == organizacionId, ct);
    }

    public async Task<bool> ExisteTrabajadorAsync(
        int organizacionId, int trabajadorId, CancellationToken ct = default)
    {
        return await _contexto.ProfesionalesSalud.AnyAsync(
            p => p.OrganizacionId == organizacionId && p.TrabajadorId == trabajadorId, ct);
    }

    public async Task AgregarAsync(ProfesionalSalud profesional, CancellationToken ct = default)
    {
        await _contexto.ProfesionalesSalud.AddAsync(profesional, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("El trabajador ya está registrado como profesional de salud.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
