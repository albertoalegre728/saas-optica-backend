using Optica.Application.Common.Exceptions;
using Optica.Application.FocalidadesLuna;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class FocalidadLunaRepositorioFake : IFocalidadLunaRepository
{
    private readonly List<FocalidadLuna> _focalidades = new();
    private int _siguienteId = 1;

    public IReadOnlyList<FocalidadLuna> Todas => _focalidades;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(FocalidadLuna focalidad)
    {
        if (focalidad.Id == 0)
        {
            focalidad.AsignarId(_siguienteId++);
        }

        _focalidades.Add(focalidad);
    }

    public Task<IReadOnlyList<FocalidadLuna>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<FocalidadLuna> resultado = _focalidades
            .Where(f => activo is null || f.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<FocalidadLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_focalidades.FirstOrDefault(f => f.Id == id));
    }

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _focalidades.Any(f =>
            f.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || f.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(FocalidadLuna focalidad, CancellationToken ct = default)
    {
        focalidad.AsignarId(_siguienteId++);
        _focalidades.Add(focalidad);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe una focalidad con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
