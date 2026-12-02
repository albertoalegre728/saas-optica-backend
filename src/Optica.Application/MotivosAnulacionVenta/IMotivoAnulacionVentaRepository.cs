using Optica.Domain.Entities;

namespace Optica.Application.MotivosAnulacionVenta;

public interface IMotivoAnulacionVentaRepository
{
    Task<IReadOnlyList<MotivoAnulacionVenta>> ListarAsync(
        bool? activo, CancellationToken ct = default);

    Task<MotivoAnulacionVenta?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(
        string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(MotivoAnulacionVenta motivo, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
