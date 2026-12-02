using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class OrganizacionRepositorioFake : IOrganizacionRepository
{
    private readonly List<Organizacion> _organizaciones = new();
    private int _siguienteId = 1;

    public IReadOnlyList<Organizacion> Todos => _organizaciones;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(Organizacion organizacion)
    {
        if (organizacion.Id == 0)
        {
            organizacion.AsignarId(_siguienteId++);
        }

        _organizaciones.Add(organizacion);
    }

    public Task<IReadOnlyList<Organizacion>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<Organizacion> resultado = _organizaciones
            .Where(o => activo is null || o.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<Organizacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_organizaciones.FirstOrDefault(o => o.Id == id));
    }

    public Task<bool> ExisteRucAsync(string ruc, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = ruc.Trim();
        var existe = _organizaciones.Any(o =>
            o.Ruc == normalizado &&
            (excluirId is null || o.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(Organizacion organizacion, CancellationToken ct = default)
    {
        organizacion.AsignarId(_siguienteId++);
        _organizaciones.Add(organizacion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe una organización con el RUC indicado.");
        }

        return Task.CompletedTask;
    }
}
