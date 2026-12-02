using Optica.Domain.Entities;

namespace Optica.Application.CausasMovimiento;

public interface ICausaMovimientoRepository
{
    Task<IReadOnlyList<CausaMovimiento>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<CausaMovimiento?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteDescripcionAsync(
        string descripcion, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(CausaMovimiento causa, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
