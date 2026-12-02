using Optica.Application.Common.Exceptions;
using Optica.Application.TecnologiasLuna;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class TecnologiaLunaRepositorioFake : ITecnologiaLunaRepository
{
    private readonly List<TecnologiaLuna> _tecnologias = new();
    private int _siguienteId = 1;

    public IReadOnlyList<TecnologiaLuna> Todas => _tecnologias;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(TecnologiaLuna tecnologia)
    {
        if (tecnologia.Id == 0)
        {
            tecnologia.AsignarId(_siguienteId++);
        }

        _tecnologias.Add(tecnologia);
    }

    public Task<IReadOnlyList<TecnologiaLuna>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<TecnologiaLuna> resultado = _tecnologias
            .Where(t => activo is null || t.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<TecnologiaLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_tecnologias.FirstOrDefault(t => t.Id == id));
    }

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _tecnologias.Any(t =>
            t.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || t.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(TecnologiaLuna tecnologia, CancellationToken ct = default)
    {
        tecnologia.AsignarId(_siguienteId++);
        _tecnologias.Add(tecnologia);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe una tecnología con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
