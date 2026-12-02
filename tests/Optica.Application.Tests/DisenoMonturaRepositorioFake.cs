using Optica.Application.Common.Exceptions;
using Optica.Application.DisenosMontura;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class DisenoMonturaRepositorioFake : IDisenoMonturaRepository
{
    private readonly List<DisenoMontura> _disenos = new();
    private int _siguienteId = 1;

    public IReadOnlyList<DisenoMontura> Todos => _disenos;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(DisenoMontura diseno)
    {
        if (diseno.Id == 0)
        {
            diseno.AsignarId(_siguienteId++);
        }

        _disenos.Add(diseno);
    }

    public Task<IReadOnlyList<DisenoMontura>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<DisenoMontura> resultado = _disenos
            .Where(d => activo is null || d.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<DisenoMontura?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_disenos.FirstOrDefault(d => d.Id == id));
    }

    public Task<bool> ExisteDescripcionAsync(string descripcion, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizada = descripcion.Trim().ToLowerInvariant();
        var existe = _disenos.Any(d =>
            d.Descripcion.ToLowerInvariant() == normalizada &&
            (excluirId is null || d.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(DisenoMontura diseno, CancellationToken ct = default)
    {
        diseno.AsignarId(_siguienteId++);
        _disenos.Add(diseno);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe un diseño con la misma descripción.");
        }

        return Task.CompletedTask;
    }
}
