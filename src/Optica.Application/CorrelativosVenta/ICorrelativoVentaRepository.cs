using Optica.Domain.Entities;

namespace Optica.Application.CorrelativosVenta;

public record CorrelativoAsignado(string Serie, long Numero);

public interface ICorrelativoVentaRepository
{
    Task<bool> ExistePorTiendaAsync(int tiendaId, CancellationToken ct = default);

    Task<CorrelativoVenta?> ObtenerPorTiendaAsync(
        int organizacionId, int tiendaId, CancellationToken ct = default);

    Task<CorrelativoVenta?> ObtenerPorIdAsync(
        int organizacionId, int id, CancellationToken ct = default);

    Task AgregarAsync(CorrelativoVenta correlativo, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);

    Task<CorrelativoAsignado> ObtenerSiguienteNumeroAsync(
        int tiendaId, CancellationToken ct = default);
}
