using Optica.Application.Common.Exceptions;
using Optica.Application.CorrelativosVenta;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class CorrelativoVentaRepositorioFake : ICorrelativoVentaRepository
{
    private readonly List<CorrelativoVenta> _correlativos = new();
    private readonly Dictionary<int, long> _siguientes = new();
    private int _siguienteId = 1;

    public IReadOnlyList<CorrelativoVenta> Todos => _correlativos;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(CorrelativoVenta correlativo)
    {
        if (correlativo.Id == 0)
        {
            correlativo.AsignarId(_siguienteId++);
        }

        _correlativos.Add(correlativo);
        _siguientes[correlativo.TiendaId] = correlativo.UltimoNumero;
    }

    public Task<bool> ExistePorTiendaAsync(
        int tiendaId, CancellationToken ct = default)
    {
        return Task.FromResult(_correlativos.Any(c => c.TiendaId == tiendaId));
    }

    public Task<CorrelativoVenta?> ObtenerPorTiendaAsync(
        int organizacionId, int tiendaId, CancellationToken ct = default)
    {
        return Task.FromResult(
            _correlativos.FirstOrDefault(c => c.TiendaId == tiendaId));
    }

    public Task<CorrelativoVenta?> ObtenerPorIdAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(_correlativos.FirstOrDefault(c => c.Id == id));
    }

    public Task AgregarAsync(
        CorrelativoVenta correlativo, CancellationToken ct = default)
    {
        correlativo.AsignarId(_siguienteId++);
        _correlativos.Add(correlativo);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException(
                "La tienda ya tiene una configuración de correlativo de venta.");
        }

        return Task.CompletedTask;
    }

    public Task<CorrelativoAsignado> ObtenerSiguienteNumeroAsync(
        int tiendaId, CancellationToken ct = default)
    {
        var correlativo = _correlativos.FirstOrDefault(c => c.TiendaId == tiendaId)
            ?? throw new NoEncontradoException(
                "La tienda no tiene una configuración de correlativo de venta.");

        if (!correlativo.Activo)
        {
            throw new ConflictoException(
                "La configuración de correlativo de venta está inactiva.");
        }

        var actual = _siguientes.GetValueOrDefault(
            tiendaId, correlativo.UltimoNumero);
        var numero = actual + 1;
        _siguientes[tiendaId] = numero;

        return Task.FromResult(new CorrelativoAsignado(correlativo.Serie, numero));
    }
}
