using Optica.Domain.Entities;

namespace Optica.Application.SesionesCaja;

public record SesionCajaConDetalles(
    SesionCaja Sesion,
    IReadOnlyList<CierreCajaDetalle> Detalles);

public interface ISesionCajaRepository
{
    Task<bool> ExisteAbiertaAsync(int tiendaId, CancellationToken ct = default);

    Task<SesionCaja?> ObtenerAbiertaPorTiendaAsync(
        int organizacionId, int tiendaId, CancellationToken ct = default);

    Task<SesionCajaConDetalles?> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default);

    Task<IReadOnlyList<SesionCajaConDetalles>> ListarAsync(
        int organizacionId,
        IReadOnlyCollection<int> tiendaIds,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        bool? abierta,
        CancellationToken ct = default);

    Task AgregarAsync(SesionCaja sesion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
