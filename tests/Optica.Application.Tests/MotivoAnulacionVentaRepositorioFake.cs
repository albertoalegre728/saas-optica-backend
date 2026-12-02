using Optica.Application.Common.Exceptions;
using Optica.Application.MotivosAnulacionVenta;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class MotivoAnulacionVentaRepositorioFake : IMotivoAnulacionVentaRepository
{
    private readonly List<MotivoAnulacionVenta> _motivos = new();
    private int _siguienteId = 1;

    public IReadOnlyList<MotivoAnulacionVenta> Todos => _motivos;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(MotivoAnulacionVenta motivo)
    {
        if (motivo.Id == 0)
        {
            motivo.AsignarId(_siguienteId++);
        }

        _motivos.Add(motivo);
    }

    public Task<IReadOnlyList<MotivoAnulacionVenta>> ListarAsync(
        bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<MotivoAnulacionVenta> resultado = _motivos
            .Where(m => activo is null || m.Activo == activo)
            .OrderBy(m => m.Nombre)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<MotivoAnulacionVenta?> ObtenerPorIdAsync(
        int id, CancellationToken ct = default)
    {
        return Task.FromResult(_motivos.FirstOrDefault(m => m.Id == id));
    }

    public Task<bool> ExisteNombreAsync(
        string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _motivos.Any(m =>
            m.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || m.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(
        MotivoAnulacionVenta motivo, CancellationToken ct = default)
    {
        motivo.AsignarId(_siguienteId++);
        _motivos.Add(motivo);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException(
                "Ya existe un motivo de anulación con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
