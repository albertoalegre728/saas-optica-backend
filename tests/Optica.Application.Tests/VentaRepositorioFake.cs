using Optica.Application.Common.Exceptions;
using Optica.Application.Ventas;
using Optica.Domain.Entities;
using Optica.Domain.Enums;

namespace Optica.Application.Tests;

internal sealed class VentaRepositorioFake : IVentaRepository
{
    private readonly List<Venta> _ventas = new();
    private readonly List<DetalleVenta> _detalles = new();
    private int _siguienteVentaId = 1;
    private int _siguienteDetalleId = 1;

    public IReadOnlyList<Venta> Ventas => _ventas;
    public IReadOnlyList<DetalleVenta> Detalles => _detalles;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public Task<VentaConDetalles?> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        var venta = _ventas.FirstOrDefault(v => v.Id == id);

        if (venta is null)
        {
            return Task.FromResult<VentaConDetalles?>(null);
        }

        return Task.FromResult<VentaConDetalles?>(new VentaConDetalles(
            venta, _detalles.Where(d => d.VentaId == id).ToList()));
    }

    public Task<Venta?> ObtenerEntidadAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(_ventas.FirstOrDefault(v => v.Id == id));
    }

    public Task<IReadOnlyList<VentaConDetalles>> ListarAsync(
        int organizacionId,
        IReadOnlyCollection<int> tiendaIds,
        int? clienteId,
        int? trabajadorId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        EstadoOrden? estadoOrden,
        bool? activo,
        CancellationToken ct = default)
    {
        IReadOnlyList<VentaConDetalles> resultado = _ventas
            .Where(v => tiendaIds.Contains(v.TiendaId))
            .Where(v => clienteId is null || v.ClienteId == clienteId)
            .Where(v => trabajadorId is null || v.TrabajadorId == trabajadorId)
            .Where(v => desde is null || v.Fecha >= desde)
            .Where(v => hasta is null || v.Fecha <= hasta)
            .Where(v => estadoOrden is null || v.EstadoOrden == estadoOrden)
            .Where(v => activo is null || v.Activo == activo)
            .OrderByDescending(v => v.Fecha)
            .ThenByDescending(v => v.Id)
            .Select(v => new VentaConDetalles(
                v, _detalles.Where(d => d.VentaId == v.Id).ToList()))
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task AgregarVentaAsync(Venta venta, CancellationToken ct = default)
    {
        venta.AsignarId(_siguienteVentaId++);
        _ventas.Add(venta);
        return Task.CompletedTask;
    }

    public Task AgregarDetalleAsync(DetalleVenta detalle, CancellationToken ct = default)
    {
        detalle.AsignarId(_siguienteDetalleId++);
        _detalles.Add(detalle);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException(
                "La numeración de la venta ya existe para la tienda.");
        }

        return Task.CompletedTask;
    }

    public void Limpiar()
    {
        _ventas.Clear();
        _detalles.Clear();
    }
}
