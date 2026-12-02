using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.PlatformUsers;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class PlatformUserRepository : IPlatformUserRepository
{
    private readonly AppDbContext _contexto;

    public PlatformUserRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<PlatformUser>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.PlatformUsers.AsNoTracking();

        if (activo is not null)
        {
            consulta = consulta.Where(u => u.Activo == activo);
        }

        return await consulta.OrderBy(u => u.Username).ToListAsync(ct);
    }

    public async Task<PlatformUser?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return await _contexto.PlatformUsers.FirstOrDefaultAsync(u => u.Id == id, ct);
    }

    public async Task<PlatformUser?> ObtenerPorUsernameAsync(string username, CancellationToken ct = default)
    {
        var normalizado = username.ToLowerInvariant();

        return await _contexto.PlatformUsers.FirstOrDefaultAsync(
            u => u.Username.ToLower() == normalizado,
            ct);
    }

    public async Task<bool> ExisteUsernameAsync(string username, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = username.ToLowerInvariant();

        return await _contexto.PlatformUsers.AnyAsync(
            u => u.Username.ToLower() == normalizado &&
                 (excluirId == null || u.Id != excluirId),
            ct);
    }

    public async Task<bool> ExisteEmailAsync(string email, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = email.ToLowerInvariant();

        return await _contexto.PlatformUsers.AnyAsync(
            u => u.Email.ToLower() == normalizado &&
                 (excluirId == null || u.Id != excluirId),
            ct);
    }

    public async Task AgregarAsync(PlatformUser usuario, CancellationToken ct = default)
    {
        await _contexto.PlatformUsers.AddAsync(usuario, ct);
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
                "Ya existe un usuario de plataforma con el mismo nombre de usuario o correo.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }
}
