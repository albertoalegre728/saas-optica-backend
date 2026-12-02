using Optica.Application.Common.Exceptions;
using Optica.Application.Laboratorios;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class LaboratorioRepositorioFake : ILaboratorioRepository
{
    private readonly List<Laboratorio> _laboratorios = new();
    private int _siguienteId = 1;

    public IReadOnlyList<Laboratorio> Todos => _laboratorios;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(Laboratorio laboratorio)
    {
        if (laboratorio.Id == 0)
        {
            laboratorio.AsignarId(_siguienteId++);
        }

        _laboratorios.Add(laboratorio);
    }

    public Task<IReadOnlyList<Laboratorio>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<Laboratorio> resultado = _laboratorios
            .Where(l => activo is null || l.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<Laboratorio?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_laboratorios.FirstOrDefault(l => l.Id == id));
    }

    public Task<bool> ExisteProveedorAsync(int proveedorId, CancellationToken ct = default)
    {
        return Task.FromResult(_laboratorios.Any(l => l.ProveedorId == proveedorId));
    }

    public Task AgregarAsync(Laboratorio laboratorio, CancellationToken ct = default)
    {
        laboratorio.AsignarId(_siguienteId++);
        _laboratorios.Add(laboratorio);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Conflicto de unicidad.");
        }

        return Task.CompletedTask;
    }
}
