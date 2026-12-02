using Optica.Domain.Entities;

namespace Optica.Application.Movimientos;

public record MovimientoConDetalles(
    Movimiento Movimiento,
    IReadOnlyList<MovimientoDetalle> Detalles);

public interface IMovimientoRepository
{
    Task<MovimientoConDetalles?> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default);

    Task<IReadOnlyList<MovimientoConDetalles>> ListarAsync(
        int organizacionId,
        int? productoId,
        int? ubicacionId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        CancellationToken ct = default);

    Task AgregarMovimientoAsync(Movimiento movimiento, CancellationToken ct = default);

    Task AgregarDetalleAsync(MovimientoDetalle detalle, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
