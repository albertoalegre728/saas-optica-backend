using Optica.Application.Common.Exceptions;
using Optica.Application.TratamientosLuna;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class TratamientoLunaRepositorioFake : ITratamientoLunaRepository
{
    private readonly List<TratamientoLuna> _tratamientos = new();
    private int _siguienteId = 1;

    public IReadOnlyList<TratamientoLuna> Todos => _tratamientos;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(TratamientoLuna tratamiento)
    {
        if (tratamiento.Id == 0)
        {
            tratamiento.AsignarId(_siguienteId++);
        }

        _tratamientos.Add(tratamiento);
    }

    public Task<IReadOnlyList<TratamientoLuna>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<TratamientoLuna> resultado = _tratamientos
            .Where(t => activo is null || t.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<TratamientoLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_tratamientos.FirstOrDefault(t => t.Id == id));
    }

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _tratamientos.Any(t =>
            t.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || t.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(TratamientoLuna tratamiento, CancellationToken ct = default)
    {
        tratamiento.AsignarId(_siguienteId++);
        _tratamientos.Add(tratamiento);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe un tratamiento con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
