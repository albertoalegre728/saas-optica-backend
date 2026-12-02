using Optica.Domain.Entities;

namespace Optica.Application.MaterialesLuna;

public interface IMaterialLunaRepository
{
    Task<IReadOnlyList<MaterialLuna>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<MaterialLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(MaterialLuna material, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
