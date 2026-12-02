using Optica.Application.Common.Exceptions;
using Optica.Application.MediosPago;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class MedioPagoRepositorioFake : IMedioPagoRepository
{
    private readonly List<MedioPago> _medios = new();
    private int _siguienteId = 1;

    public IReadOnlyList<MedioPago> Todos => _medios;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(MedioPago medio)
    {
        if (medio.Id == 0)
        {
            medio.AsignarId(_siguienteId++);
        }

        _medios.Add(medio);
    }

    public Task<IReadOnlyList<MedioPago>> ListarAsync(
        bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<MedioPago> resultado = _medios
            .Where(m => activo is null || m.Activo == activo)
            .OrderBy(m => m.Nombre)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<MedioPago?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_medios.FirstOrDefault(m => m.Id == id));
    }

    public Task<bool> ExisteNombreAsync(
        string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _medios.Any(m =>
            m.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || m.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(MedioPago medio, CancellationToken ct = default)
    {
        medio.AsignarId(_siguienteId++);
        _medios.Add(medio);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe un medio de pago con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
