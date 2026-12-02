using Microsoft.EntityFrameworkCore;
using Optica.Application.ContactosOrganizacion;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class ContactoOrganizacionRepository : IContactoOrganizacionRepository
{
    private readonly AppDbContext _contexto;

    public ContactoOrganizacionRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<ContactoOrganizacion>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.ContactosOrganizacion
            .AsNoTracking()
            .Where(c => c.OrganizacionId == organizacionId);

        if (activo is not null)
        {
            consulta = consulta.Where(c => c.Activo == activo);
        }

        return await consulta
            .OrderBy(c => c.ApellidoPaterno)
            .ThenBy(c => c.ApellidoMaterno)
            .ThenBy(c => c.Nombres)
            .ToListAsync(ct);
    }

    public async Task<ContactoOrganizacion?> ObtenerPorIdAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        return await _contexto.ContactosOrganizacion.FirstOrDefaultAsync(
            c => c.Id == id && c.OrganizacionId == organizacionId, ct);
    }

    public async Task<ContactoOrganizacion?> ObtenerPrincipalActivoAsync(
        int organizacionId, int? excluirId = null, CancellationToken ct = default)
    {
        return await _contexto.ContactosOrganizacion.FirstOrDefaultAsync(
            c => c.OrganizacionId == organizacionId &&
                 c.EsPrincipal &&
                 c.Activo &&
                 (excluirId == null || c.Id != excluirId),
            ct);
    }

    public async Task AgregarAsync(ContactoOrganizacion contacto, CancellationToken ct = default)
    {
        await _contexto.ContactosOrganizacion.AddAsync(contacto, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        await _contexto.SaveChangesAsync(ct);
    }
}
