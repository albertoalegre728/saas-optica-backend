using Optica.Domain.Entities;

namespace Optica.Application.Proveedores;

public interface IOrganizacionProveedorRepository
{
    Task<OrganizacionProveedor?> ObtenerAsync(
        int organizacionId, int proveedorId, CancellationToken ct = default);

    Task<IReadOnlyList<OrganizacionProveedor>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default);

    Task AgregarAsync(OrganizacionProveedor asociacion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
