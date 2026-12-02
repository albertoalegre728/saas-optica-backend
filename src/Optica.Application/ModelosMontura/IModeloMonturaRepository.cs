using Optica.Domain.Entities;

namespace Optica.Application.ModelosMontura;

public interface IModeloMonturaRepository
{
    Task<IReadOnlyList<ModeloMontura>> ListarAsync(bool? activo, int? marcaId, CancellationToken ct = default);

    Task<ModeloMontura?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreEnMarcaAsync(
        string nombre, int marcaId, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(ModeloMontura modelo, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
