using Optica.Application.Common.Exceptions;
using Optica.Application.Familias;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class FamiliaRepositorioFake : IFamiliaRepository
{
    private readonly List<Familia> _familias = new();
    private int _siguienteId = 1;

    public IReadOnlyList<Familia> Todas => _familias;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(Familia familia)
    {
        if (familia.Id == 0)
        {
            familia.AsignarId(_siguienteId++);
        }

        _familias.Add(familia);
    }

    public Task<IReadOnlyList<Familia>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<Familia> resultado = _familias
            .Where(f => activo is null || f.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<Familia?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_familias.FirstOrDefault(f => f.Id == id));
    }

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _familias.Any(f =>
            f.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || f.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(Familia familia, CancellationToken ct = default)
    {
        familia.AsignarId(_siguienteId++);
        _familias.Add(familia);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe una familia con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
