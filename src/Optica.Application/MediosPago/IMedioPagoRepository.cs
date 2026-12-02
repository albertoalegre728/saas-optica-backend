using Optica.Domain.Entities;

namespace Optica.Application.MediosPago;

public interface IMedioPagoRepository
{
    Task<IReadOnlyList<MedioPago>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<MedioPago?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(
        string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(MedioPago medio, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
