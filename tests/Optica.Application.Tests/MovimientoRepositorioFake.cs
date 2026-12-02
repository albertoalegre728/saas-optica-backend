using Optica.Application.Movimientos;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class MovimientoRepositorioFake : IMovimientoRepository
{
    private readonly List<Movimiento> _movimientos = new();
    private readonly List<MovimientoDetalle> _detalles = new();
    private int _siguienteMovimientoId = 1;
    private int _siguienteDetalleId = 1;

    public IReadOnlyList<Movimiento> Movimientos => _movimientos;
    public IReadOnlyList<MovimientoDetalle> Detalles => _detalles;

    public Task<MovimientoConDetalles?> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        var movimiento = _movimientos.FirstOrDefault(
            m => m.Id == id && m.OrganizacionId == organizacionId);

        if (movimiento is null)
        {
            return Task.FromResult<MovimientoConDetalles?>(null);
        }

        return Task.FromResult<MovimientoConDetalles?>(new MovimientoConDetalles(
            movimiento, _detalles.Where(d => d.MovimientoId == movimiento.Id).ToList()));
    }

    public Task<IReadOnlyList<MovimientoConDetalles>> ListarAsync(
        int organizacionId,
        int? productoId,
        int? ubicacionId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        CancellationToken ct = default)
    {
        var consulta = _movimientos
            .Where(m => m.OrganizacionId == organizacionId)
            .Where(m => desde is null || m.FechaHora >= desde)
            .Where(m => hasta is null || m.FechaHora <= hasta)
            .Where(m => productoId is null || _detalles.Any(d =>
                d.MovimientoId == m.Id && d.ProductoId == productoId))
            .Where(m => ubicacionId is null || _detalles.Any(d =>
                d.MovimientoId == m.Id && d.UbicacionId == ubicacionId))
            .OrderByDescending(m => m.FechaHora)
            .ThenByDescending(m => m.Id)
            .ToList();

        IReadOnlyList<MovimientoConDetalles> resultado = consulta
            .Select(m => new MovimientoConDetalles(
                m, _detalles.Where(d => d.MovimientoId == m.Id).ToList()))
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task AgregarMovimientoAsync(Movimiento movimiento, CancellationToken ct = default)
    {
        movimiento.AsignarId(_siguienteMovimientoId++);
        _movimientos.Add(movimiento);
        return Task.CompletedTask;
    }

    public Task AgregarDetalleAsync(MovimientoDetalle detalle, CancellationToken ct = default)
    {
        detalle.AsignarId(_siguienteDetalleId++);
        _detalles.Add(detalle);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }

    public void Limpiar()
    {
        _movimientos.Clear();
        _detalles.Clear();
    }
}
