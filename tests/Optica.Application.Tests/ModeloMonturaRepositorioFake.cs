using Optica.Application.Common.Exceptions;
using Optica.Application.ModelosMontura;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class ModeloMonturaRepositorioFake : IModeloMonturaRepository
{
    private readonly List<ModeloMontura> _modelos = new();
    private int _siguienteId = 1;

    public IReadOnlyList<ModeloMontura> Todos => _modelos;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(ModeloMontura modelo)
    {
        if (modelo.Id == 0)
        {
            modelo.AsignarId(_siguienteId++);
        }

        _modelos.Add(modelo);
    }

    public Task<IReadOnlyList<ModeloMontura>> ListarAsync(
        bool? activo, int? marcaId, CancellationToken ct = default)
    {
        IReadOnlyList<ModeloMontura> resultado = _modelos
            .Where(m => (activo is null || m.Activo == activo) && (marcaId is null || m.MarcaId == marcaId))
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<ModeloMontura?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_modelos.FirstOrDefault(m => m.Id == id));
    }

    public Task<bool> ExisteNombreEnMarcaAsync(
        string nombre, int marcaId, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _modelos.Any(m =>
            m.MarcaId == marcaId &&
            m.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || m.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(ModeloMontura modelo, CancellationToken ct = default)
    {
        modelo.AsignarId(_siguienteId++);
        _modelos.Add(modelo);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe un modelo con el mismo nombre en la marca.");
        }

        return Task.CompletedTask;
    }
}
