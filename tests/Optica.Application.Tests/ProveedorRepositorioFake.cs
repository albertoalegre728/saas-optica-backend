using Optica.Application.Proveedores;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class ProveedorRepositorioFake : IProveedorRepository
{
    private readonly List<Proveedor> _proveedores = new();
    private int _siguienteId = 1;

    public IReadOnlyList<Proveedor> Todos => _proveedores;

    public void Sembrar(Proveedor proveedor)
    {
        if (proveedor.Id == 0)
        {
            proveedor.AsignarId(_siguienteId++);
        }

        _proveedores.Add(proveedor);
    }

    public Task<Proveedor?> ObtenerPorRucAsync(string ruc, CancellationToken ct = default)
    {
        return Task.FromResult(_proveedores.FirstOrDefault(p => p.Ruc == ruc));
    }

    public Task<Proveedor?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_proveedores.FirstOrDefault(p => p.Id == id));
    }

    public Task<IReadOnlyList<Proveedor>> ObtenerPorIdsAsync(
        IReadOnlyCollection<int> ids, CancellationToken ct = default)
    {
        IReadOnlyList<Proveedor> resultado = _proveedores.Where(p => ids.Contains(p.Id)).ToList();
        return Task.FromResult(resultado);
    }

    public Task<bool> ExisteRucAsync(string ruc, int? excluirId = null, CancellationToken ct = default)
    {
        var existe = _proveedores.Any(p => p.Ruc == ruc && (excluirId is null || p.Id != excluirId));
        return Task.FromResult(existe);
    }

    public Task AgregarAsync(Proveedor proveedor, CancellationToken ct = default)
    {
        proveedor.AsignarId(_siguienteId++);
        _proveedores.Add(proveedor);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
