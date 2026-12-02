using Optica.Application.Common.Exceptions;
using Optica.Application.DisenosLuna;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class DisenoLunaRepositorioFake : IDisenoLunaRepository
{
    private readonly List<DisenoLuna> _disenos = new();
    private int _siguienteId = 1;

    public IReadOnlyList<DisenoLuna> Todos => _disenos;

    public void Sembrar(DisenoLuna diseno)
    {
        if (diseno.Id == 0)
        {
            diseno.AsignarId(_siguienteId++);
        }

        _disenos.Add(diseno);
    }

    public Task<IReadOnlyList<DisenoLuna>> ListarAsync(CancellationToken ct = default)
    {
        IReadOnlyList<DisenoLuna> resultado = _disenos.OrderBy(d => d.Nombre).ToList();
        return Task.FromResult(resultado);
    }

    public Task<DisenoLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_disenos.FirstOrDefault(d => d.Id == id));
    }

    public Task<bool> ExisteNombreAsync(
        string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _disenos.Any(d =>
            d.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || d.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(DisenoLuna diseno, CancellationToken ct = default)
    {
        diseno.AsignarId(_siguienteId++);
        _disenos.Add(diseno);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
