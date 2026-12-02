using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Usuarios;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class UsuarioRepository : IUsuarioRepository
{
    private readonly AppDbContext _contexto;

    public UsuarioRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<Usuario>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.Usuarios
            .AsNoTracking()
            .Where(u => u.OrganizacionId == organizacionId);

        if (activo is not null)
        {
            consulta = consulta.Where(u => u.Activo == activo);
        }

        return await consulta.OrderBy(u => u.Username).ToListAsync(ct);
    }

    public async Task<Usuario?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.Usuarios.FirstOrDefaultAsync(
            u => u.Id == id && u.OrganizacionId == organizacionId, ct);
    }

    public async Task<Usuario?> ObtenerPorUsernameAsync(string username, CancellationToken ct = default)
    {
        var normalizado = username.ToLowerInvariant();

        return await _contexto.Usuarios.FirstOrDefaultAsync(
            u => u.Username.ToLower() == normalizado, ct);
    }

    public async Task<bool> ExisteUsernameAsync(
        string username, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = username.ToLowerInvariant();

        return await _contexto.Usuarios.AnyAsync(
            u => u.Username.ToLower() == normalizado &&
                 (excluirId == null || u.Id != excluirId),
            ct);
    }

    public async Task<bool> ExisteEmailAsync(
        int organizacionId, string email, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = email.ToLowerInvariant();

        return await _contexto.Usuarios.AnyAsync(
            u => u.OrganizacionId == organizacionId &&
                 u.Email.ToLower() == normalizado &&
                 (excluirId == null || u.Id != excluirId),
            ct);
    }

    public async Task AgregarAsync(Usuario usuario, CancellationToken ct = default)
    {
        await _contexto.Usuarios.AddAsync(usuario, ct);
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
                "Ya existe un usuario con el mismo username o correo en la organización.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
