using Optica.Application.Common.Exceptions;
using Optica.Application.MarcasMontura;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class MarcaMonturaRepositorioFake : IMarcaMonturaRepository
{
    private readonly List<MarcaMontura> _marcas = new();
    private int _siguienteId = 1;

    public IReadOnlyList<MarcaMontura> Todos => _marcas;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(MarcaMontura marca)
    {
        if (marca.Id == 0)
        {
            marca.AsignarId(_siguienteId++);
        }

        _marcas.Add(marca);
    }

    public Task<IReadOnlyList<MarcaMontura>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<MarcaMontura> resultado = _marcas
            .Where(m => activo is null || m.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<MarcaMontura?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_marcas.FirstOrDefault(m => m.Id == id));
    }

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _marcas.Any(m =>
            m.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || m.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(MarcaMontura marca, CancellationToken ct = default)
    {
        marca.AsignarId(_siguienteId++);
        _marcas.Add(marca);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe una marca con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
