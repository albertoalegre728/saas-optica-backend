using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.EmpresasFiscales;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class EmpresaFiscalRepository : IEmpresaFiscalRepository
{
    private readonly AppDbContext _contexto;

    public EmpresaFiscalRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<EmpresaFiscal?> ObtenerPorOrganizacionAsync(
        int organizacionId, CancellationToken ct = default)
    {
        return await _contexto.EmpresasFiscales.FirstOrDefaultAsync(
            e => e.OrganizacionId == organizacionId, ct);
    }

    public async Task<bool> ExisteRucAsync(string ruc, int? excluirId = null, CancellationToken ct = default)
    {
        return await _contexto.EmpresasFiscales.AnyAsync(
            e => e.Ruc == ruc && (excluirId == null || e.Id != excluirId), ct);
    }

    public async Task AgregarAsync(EmpresaFiscal empresa, CancellationToken ct = default)
    {
        await _contexto.EmpresasFiscales.AddAsync(empresa, ct);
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
                "Conflicto de unicidad: RUC duplicado o la organización ya tiene una empresa fiscal.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
