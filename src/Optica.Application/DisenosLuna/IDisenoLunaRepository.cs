using Optica.Domain.Entities;

namespace Optica.Application.DisenosLuna;

public interface IDisenoLunaRepository
{
    Task<IReadOnlyList<DisenoLuna>> ListarAsync(CancellationToken ct = default);

    Task<DisenoLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(DisenoLuna diseno, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
