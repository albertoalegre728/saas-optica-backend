using Optica.Application.Common.Exceptions;
using Optica.Application.ProfesionalesSalud;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class ProfesionalSaludRepositorioFake : IProfesionalSaludRepository
{
    private readonly List<ProfesionalSalud> _profesionales = new();
    private int _siguienteId = 1;

    public IReadOnlyList<ProfesionalSalud> Todos => _profesionales;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(ProfesionalSalud profesional)
    {
        if (profesional.Id == 0)
        {
            profesional.AsignarId(_siguienteId++);
        }

        _profesionales.Add(profesional);
    }

    public Task<IReadOnlyList<ProfesionalSalud>> ListarAsync(
        int organizacionId, bool incluirInactivos, CancellationToken ct = default)
    {
        IReadOnlyList<ProfesionalSalud> resultado = _profesionales
            .Where(p => p.OrganizacionId == organizacionId)
            .Where(p => incluirInactivos || p.Activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<ProfesionalSalud?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(
            _profesionales.FirstOrDefault(p => p.Id == id && p.OrganizacionId == organizacionId));
    }

    public Task<bool> ExisteTrabajadorAsync(int organizacionId, int trabajadorId, CancellationToken ct = default)
    {
        return Task.FromResult(
            _profesionales.Any(p => p.OrganizacionId == organizacionId && p.TrabajadorId == trabajadorId));
    }

    public Task AgregarAsync(ProfesionalSalud profesional, CancellationToken ct = default)
    {
        profesional.AsignarId(_siguienteId++);
        _profesionales.Add(profesional);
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
