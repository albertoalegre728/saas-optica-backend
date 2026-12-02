using Microsoft.EntityFrameworkCore;
using Optica.Application.Proveedores;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class OrganizacionProveedorRepository : IOrganizacionProveedorRepository
{
    private readonly AppDbContext _contexto;

    public OrganizacionProveedorRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<OrganizacionProveedor?> ObtenerAsync(
        int organizacionId, int proveedorId, CancellationToken ct = default)
    {
        return await _contexto.OrganizacionProveedores.FirstOrDefaultAsync(
            op => op.OrganizacionId == organizacionId && op.ProveedorId == proveedorId, ct);
    }

    public async Task<IReadOnlyList<OrganizacionProveedor>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        var consulta = _contexto.OrganizacionProveedores
            .AsNoTracking()
            .Where(op => op.OrganizacionId == organizacionId);

        if (activo is not null)
        {
            consulta = consulta.Where(op => op.Activo == activo);
        }

        return await consulta.OrderBy(op => op.ProveedorId).ToListAsync(ct);
    }

    public async Task AgregarAsync(OrganizacionProveedor asociacion, CancellationToken ct = default)
    {
        await _contexto.OrganizacionProveedores.AddAsync(asociacion, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        await _contexto.SaveChangesAsync(ct);
    }
}
