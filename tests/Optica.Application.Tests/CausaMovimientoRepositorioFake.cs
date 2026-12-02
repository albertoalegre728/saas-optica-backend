using Optica.Application.CausasMovimiento;
using Optica.Application.Common.Exceptions;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class CausaMovimientoRepositorioFake : ICausaMovimientoRepository
{
    private readonly List<CausaMovimiento> _causas = new();
    private int _siguienteId = 1;

    public IReadOnlyList<CausaMovimiento> Todas => _causas;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(CausaMovimiento causa)
    {
        if (causa.Id == 0)
        {
            causa.AsignarId(_siguienteId++);
        }

        _causas.Add(causa);
    }

    public Task<IReadOnlyList<CausaMovimiento>> ListarAsync(
        bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<CausaMovimiento> resultado = _causas
            .Where(c => activo is null || c.Activo == activo)
            .OrderBy(c => c.Descripcion)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<CausaMovimiento?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_causas.FirstOrDefault(c => c.Id == id));
    }

    public Task<bool> ExisteDescripcionAsync(
        string descripcion, int? excluirId = null, CancellationToken ct = default)
    {
        var existe = _causas.Any(c =>
            c.Descripcion == descripcion &&
            (excluirId is null || c.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(CausaMovimiento causa, CancellationToken ct = default)
    {
        causa.AsignarId(_siguienteId++);
        _causas.Add(causa);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe una causa con la misma descripción.");
        }

        return Task.CompletedTask;
    }
}
