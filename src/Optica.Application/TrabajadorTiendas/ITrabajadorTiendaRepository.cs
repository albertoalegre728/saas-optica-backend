using Optica.Domain.Entities;

namespace Optica.Application.TrabajadorTiendas;

public interface ITrabajadorTiendaRepository
{
    Task<IReadOnlyList<TrabajadorTienda>> ListarPorTrabajadorAsync(
        int organizacionId, int trabajadorId, bool incluirHistoricos, CancellationToken ct = default);

    Task<IReadOnlyList<TrabajadorTienda>> ListarPorTiendaAsync(
        int organizacionId, int tiendaId, bool incluirHistoricos, CancellationToken ct = default);

    Task<TrabajadorTienda?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default);

    Task<bool> ExisteActivaAsync(
        int organizacionId, int trabajadorId, int tiendaId, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(TrabajadorTienda asignacion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
