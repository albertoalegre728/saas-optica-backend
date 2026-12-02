using Optica.Domain.Entities;

namespace Optica.Application.DisenosMontura;

public interface IDisenoMonturaRepository
{
    Task<IReadOnlyList<DisenoMontura>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<DisenoMontura?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteDescripcionAsync(string descripcion, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(DisenoMontura diseno, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
