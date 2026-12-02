using Optica.Application.Common.Exceptions;
using Optica.Application.IndicesRefraccion;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class IndiceRefraccionRepositorioFake : IIndiceRefraccionRepository
{
    private readonly List<IndiceRefraccion> _indices = new();
    private int _siguienteId = 1;

    public IReadOnlyList<IndiceRefraccion> Todos => _indices;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(IndiceRefraccion indice)
    {
        if (indice.Id == 0)
        {
            indice.AsignarId(_siguienteId++);
        }

        _indices.Add(indice);
    }

    public Task<IReadOnlyList<IndiceRefraccion>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<IndiceRefraccion> resultado = _indices
            .Where(i => activo is null || i.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<IndiceRefraccion?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_indices.FirstOrDefault(i => i.Id == id));
    }

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _indices.Any(i =>
            i.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || i.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(IndiceRefraccion indice, CancellationToken ct = default)
    {
        indice.AsignarId(_siguienteId++);
        _indices.Add(indice);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe un índice de refracción con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
