namespace Optica.Application.Movimientos;

public interface IInventarioRepository
{
    Task AsegurarFilaAsync(
        int organizacionId, int productoId, int ubicacionId, CancellationToken ct = default);

    Task AplicarDeltaAsync(
        int organizacionId, int productoId, int ubicacionId, int delta,
        CancellationToken ct = default);
}
