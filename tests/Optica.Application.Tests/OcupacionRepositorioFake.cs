using Optica.Application.Ocupaciones;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class OcupacionRepositorioFake : IOcupacionRepository
{
    private readonly List<Ocupacion> _ocupaciones = new();
    private int _siguienteId = 1;

    public void Sembrar(Ocupacion ocupacion)
    {
        if (ocupacion.Id == 0)
        {
            ocupacion.AsignarId(_siguienteId++);
        }

        _ocupaciones.Add(ocupacion);
    }

    public Task<IReadOnlyList<Ocupacion>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<Ocupacion> resultado = _ocupaciones
            .Where(o => activo is null || o.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<Ocupacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_ocupaciones.FirstOrDefault(o => o.Id == id));
    }

    public Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _ocupaciones.Any(o =>
            o.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || o.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(Ocupacion ocupacion, CancellationToken ct = default)
    {
        ocupacion.AsignarId(_siguienteId++);
        _ocupaciones.Add(ocupacion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
