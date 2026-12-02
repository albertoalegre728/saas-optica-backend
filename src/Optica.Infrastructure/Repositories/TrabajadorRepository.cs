using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Trabajadores;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class TrabajadorRepository : ITrabajadorRepository
{
    private readonly AppDbContext _contexto;

    public TrabajadorRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Trabajador>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.Trabajadores
            .AsNoTracking()
            .Where(t => t.OrganizacionId == organizacionId);

        if (activo is not null)
        {
            consulta = consulta.Where(t => t.Activo == activo);
        }

        return await consulta.OrderBy(t => t.ApellidoPaterno).ThenBy(t => t.Nombres).ToListAsync(ct);
    }

    public async Task<Trabajador?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.Trabajadores.FirstOrDefaultAsync(
            t => t.Id == id && t.OrganizacionId == organizacionId, ct);
    }

    public async Task<Trabajador?> ObtenerPorIdGlobalAsync(
        int id, CancellationToken ct = default)
    {
        return await _contexto.Trabajadores.FirstOrDefaultAsync(t => t.Id == id, ct);
    }

    public async Task<bool> ExisteDocumentoAsync(
        int organizacionId, TipoDocumentoTrabajador tipoDocumento, string numeroDocumento,
        int? excluirId = null, CancellationToken ct = default)
    {
        return await _contexto.Trabajadores.AnyAsync(
            t => t.OrganizacionId == organizacionId &&
                 t.TipoDocumento == tipoDocumento &&
                 t.NumeroDocumento == numeroDocumento &&
                 (excluirId == null || t.Id != excluirId),
            ct);
    }

    public async Task<bool> ExisteUsuarioAsociadoAsync(
        int organizacionId, int usuarioId, int? excluirTrabajadorId = null, CancellationToken ct = default)
    {
        return await _contexto.Trabajadores.AnyAsync(
            t => t.OrganizacionId == organizacionId &&
                 t.UsuarioId == usuarioId &&
                 (excluirTrabajadorId == null || t.Id != excluirTrabajadorId),
            ct);
    }

    public async Task AgregarAsync(Trabajador trabajador, CancellationToken ct = default)
    {
        await _contexto.Trabajadores.AddAsync(trabajador, ct);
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
                "Ya existe un trabajador con el mismo documento o el usuario ya está asociado a otro trabajador.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
