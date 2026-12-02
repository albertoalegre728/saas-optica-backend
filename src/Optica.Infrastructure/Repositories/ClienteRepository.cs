using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Clientes;
using Optica.Application.Common.Exceptions;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class ClienteRepository : IClienteRepository
{
    private readonly AppDbContext _contexto;

    public ClienteRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Cliente>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.Clientes
            .AsNoTracking()
            .Where(c => c.OrganizacionId == organizacionId);

        if (activo is not null)
        {
            consulta = consulta.Where(c => c.Activo == activo);
        }

        return await consulta
            .OrderBy(c => c.ApellidoPaterno)
            .ThenBy(c => c.RazonSocial)
            .ThenBy(c => c.Id)
            .ToListAsync(ct);
    }

    public async Task<Cliente?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.Clientes.FirstOrDefaultAsync(
            c => c.Id == id && c.OrganizacionId == organizacionId, ct);
    }

    public async Task<Cliente?> ObtenerPorIdGlobalAsync(
        int id, CancellationToken ct = default)
    {
        return await _contexto.Clientes.FirstOrDefaultAsync(c => c.Id == id, ct);
    }

    public async Task<bool> ExisteDocumentoAsync(
        int organizacionId, TipoDocumento tipoDocumento, string numeroDocumento,
        int? excluirId = null, CancellationToken ct = default)
    {
        return await _contexto.Clientes.AnyAsync(
            c => c.OrganizacionId == organizacionId &&
                 c.TipoDocumento == tipoDocumento &&
                 c.NumeroDocumento == numeroDocumento &&
                 (excluirId == null || c.Id != excluirId),
            ct);
    }

    public async Task AgregarAsync(Cliente cliente, CancellationToken ct = default)
    {
        await _contexto.Clientes.AddAsync(cliente, ct);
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
                "Ya existe un cliente con el mismo documento en la organización.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
