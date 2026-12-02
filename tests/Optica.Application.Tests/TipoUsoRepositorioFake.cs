using Optica.Application.Common.Exceptions;
using Optica.Application.TiposUso;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class TipoUsoRepositorioFake : ITipoUsoRepository
{
    private readonly List<TipoUso> _tipos = new();
    private int _siguienteId = 1;

    public IReadOnlyList<TipoUso> Todos => _tipos;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(TipoUso tipoUso)
    {
        if (tipoUso.Id == 0)
        {
            tipoUso.AsignarId(_siguienteId++);
        }

        _tipos.Add(tipoUso);
    }

    public Task<IReadOnlyList<TipoUso>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<TipoUso> resultado = _tipos
            .Where(t => activo is null || t.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<TipoUso?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_tipos.FirstOrDefault(t => t.Id == id));
    }

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _tipos.Any(t =>
            t.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || t.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(TipoUso tipoUso, CancellationToken ct = default)
    {
        tipoUso.AsignarId(_siguienteId++);
        _tipos.Add(tipoUso);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe un tipo de uso con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
