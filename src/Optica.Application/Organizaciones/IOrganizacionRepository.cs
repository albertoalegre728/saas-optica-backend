using Optica.Domain.Entities;

namespace Optica.Application.Organizaciones;

public interface IOrganizacionRepository
{
    Task<IReadOnlyList<Organizacion>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<Organizacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteRucAsync(string ruc, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(Organizacion organizacion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
