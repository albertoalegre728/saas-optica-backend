using Optica.Application.Common.Exceptions;
using Optica.Application.MaterialesLuna;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class MaterialLunaRepositorioFake : IMaterialLunaRepository
{
    private readonly List<MaterialLuna> _materiales = new();
    private int _siguienteId = 1;

    public IReadOnlyList<MaterialLuna> Todos => _materiales;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(MaterialLuna material)
    {
        if (material.Id == 0)
        {
            material.AsignarId(_siguienteId++);
        }

        _materiales.Add(material);
    }

    public Task<IReadOnlyList<MaterialLuna>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<MaterialLuna> resultado = _materiales
            .Where(m => activo is null || m.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<MaterialLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_materiales.FirstOrDefault(m => m.Id == id));
    }

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _materiales.Any(m =>
            m.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || m.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(MaterialLuna material, CancellationToken ct = default)
    {
        material.AsignarId(_siguienteId++);
        _materiales.Add(material);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe un material con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
