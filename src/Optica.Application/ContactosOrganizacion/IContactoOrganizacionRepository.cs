using Optica.Domain.Entities;

namespace Optica.Application.ContactosOrganizacion;

public interface IContactoOrganizacionRepository
{
    Task<IReadOnlyList<ContactoOrganizacion>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default);

    Task<ContactoOrganizacion?> ObtenerPorIdAsync(
        int organizacionId, int id, CancellationToken ct = default);

    Task<ContactoOrganizacion?> ObtenerPrincipalActivoAsync(
        int organizacionId, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(ContactoOrganizacion contacto, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
