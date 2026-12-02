using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Laboratorios;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class LaboratorioRepository : ILaboratorioRepository
{
    private readonly AppDbContext _contexto;

    public LaboratorioRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Laboratorio>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.Laboratorios.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(l => l.Activo == activo);
        }

        return await consulta.OrderBy(l => l.Id).ToListAsync(ct);
    }

    public async Task<Laboratorio?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.Laboratorios.FirstOrDefaultAsync(l => l.Id == id, ct);
    }

    public async Task<bool> ExisteProveedorAsync(int proveedorId, CancellationToken ct = default)
    {
        return await _contexto.Laboratorios.AnyAsync(l => l.ProveedorId == proveedorId, ct);
    }

    public async Task AgregarAsync(Laboratorio laboratorio, CancellationToken ct = default)
    {
        await _contexto.Laboratorios.AddAsync(laboratorio, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException("El proveedor ya está registrado como laboratorio.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
