using Optica.Application.Common.Exceptions;
using Optica.Application.Movimientos;

namespace Optica.Application.Tests;

internal sealed class InventarioRepositorioFake : IInventarioRepository
{
    private readonly Dictionary<(int OrganizacionId, int ProductoId, int UbicacionId), int> _saldos = new();

    public Task AsegurarFilaAsync(
        int organizacionId, int productoId, int ubicacionId, CancellationToken ct = default)
    {
        _saldos.TryAdd((organizacionId, productoId, ubicacionId), 0);
        return Task.CompletedTask;
    }

    public Task AplicarDeltaAsync(
        int organizacionId,
        int productoId,
        int ubicacionId,
        int delta,
        CancellationToken ct = default)
    {
        var clave = (organizacionId, productoId, ubicacionId);
        var actual = _saldos.GetValueOrDefault(clave, 0);
        var nuevo = actual + delta;

        if (nuevo < 0)
        {
            throw new ConflictoException("Stock insuficiente para completar la operación.");
        }

        _saldos[clave] = nuevo;
        return Task.CompletedTask;
    }

    public int ObtenerCantidad(int organizacionId, int productoId, int ubicacionId)
    {
        return _saldos.GetValueOrDefault((organizacionId, productoId, ubicacionId), 0);
    }

    public Dictionary<(int OrganizacionId, int ProductoId, int UbicacionId), int> Snapshot()
    {
        return new Dictionary<(int, int, int), int>(_saldos);
    }

    public void Restaurar(
        Dictionary<(int OrganizacionId, int ProductoId, int UbicacionId), int> snapshot)
    {
        _saldos.Clear();

        foreach (var par in snapshot)
        {
            _saldos[par.Key] = par.Value;
        }
    }
}
