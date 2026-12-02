using Optica.Domain.Entities;
using Optica.Domain.Enums;

namespace Optica.Application.Ventas;

public record VentaConDetalles(
    Venta Venta,
    IReadOnlyList<DetalleVenta> Detalles);

public interface IVentaRepository
{
    Task<VentaConDetalles?> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default);

    Task<Venta?> ObtenerEntidadAsync(
        int organizacionId, int id, CancellationToken ct = default);

    Task<IReadOnlyList<VentaConDetalles>> ListarAsync(
        int organizacionId,
        IReadOnlyCollection<int> tiendaIds,
        int? clienteId,
        int? trabajadorId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        EstadoOrden? estadoOrden,
        bool? activo,
        CancellationToken ct = default);

    Task AgregarVentaAsync(Venta venta, CancellationToken ct = default);

    Task AgregarDetalleAsync(DetalleVenta detalle, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
