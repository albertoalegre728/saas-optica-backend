using Optica.Application.Common.Exceptions;
using Optica.Application.Productos;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

internal sealed class ProductoRepositorioFake : IProductoRepository
{
    private readonly List<Producto> _productos = new();
    private readonly HashSet<(int OrganizacionId, int ProductoId)> _disponibles = new();
    private readonly Dictionary<(int OrganizacionId, int ProductoId), decimal> _costos = new();
    private readonly List<OrganizacionProducto> _asociaciones = new();
    private readonly List<AtributoLuna> _atributosLuna = new();
    private readonly List<AtributoMontura> _atributosMontura = new();
    private readonly List<AtributoLenteContacto> _atributosLenteContacto = new();

    private int _siguienteProductoId = 1;
    private int _siguienteAsociacionId = 1;
    private int _siguienteAtributoId = 1;
    private int _guardados;

    public IReadOnlyList<Producto> Productos => _productos;
    public IReadOnlyList<OrganizacionProducto> Asociaciones => _asociaciones;
    public IReadOnlyList<AtributoLuna> AtributosLuna => _atributosLuna;
    public IReadOnlyList<AtributoMontura> AtributosMontura => _atributosMontura;
    public IReadOnlyList<AtributoLenteContacto> AtributosLenteContacto => _atributosLenteContacto;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }
    public bool SimularFalloAlGuardarRelacionados { get; set; }

    public void SembrarDisponible(
        int organizacionId, Producto producto, decimal precioCompra = 0m)
    {
        if (producto.Id == 0)
        {
            producto.AsignarId(_siguienteProductoId++);
        }

        _productos.Add(producto);
        _disponibles.Add((organizacionId, producto.Id));
        _costos[(organizacionId, producto.Id)] = precioCompra;
    }

    public Task<Producto?> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        return Task.FromResult(_productos.FirstOrDefault(p => p.Id == id));
    }

    public Task<decimal?> ObtenerPrecioCompraAsync(
        int organizacionId, int productoId, CancellationToken ct = default)
    {
        if (!_disponibles.Contains((organizacionId, productoId)))
        {
            return Task.FromResult<decimal?>(null);
        }

        return Task.FromResult<decimal?>(
            _costos.GetValueOrDefault((organizacionId, productoId), 0m));
    }

    public Task<Producto?> ObtenerDisponibleEnOrganizacionAsync(
        int organizacionId, int productoId, CancellationToken ct = default)
    {
        if (!_disponibles.Contains((organizacionId, productoId)))
        {
            return Task.FromResult<Producto?>(null);
        }

        return Task.FromResult(_productos.FirstOrDefault(p => p.Id == productoId));
    }

    public Task<bool> ExisteCodigoAsync(
        string codigo, int organizacionCreadoraId, CancellationToken ct = default)
    {
        var existe = _productos.Any(p =>
            p.Codigo == codigo && p.IdOrganizacionCreadora == organizacionCreadoraId);

        return Task.FromResult(existe);
    }

    public Task AgregarProductoAsync(Producto producto, CancellationToken ct = default)
    {
        producto.AsignarId(_siguienteProductoId++);
        _productos.Add(producto);
        return Task.CompletedTask;
    }

    public Task AgregarOrganizacionProductoAsync(
        OrganizacionProducto asociacion, CancellationToken ct = default)
    {
        asociacion.AsignarId(_siguienteAsociacionId++);
        _asociaciones.Add(asociacion);
        return Task.CompletedTask;
    }

    public Task AgregarAtributoLunaAsync(AtributoLuna atributo, CancellationToken ct = default)
    {
        atributo.AsignarId(_siguienteAtributoId++);
        _atributosLuna.Add(atributo);
        return Task.CompletedTask;
    }

    public Task AgregarAtributoMonturaAsync(AtributoMontura atributo, CancellationToken ct = default)
    {
        atributo.AsignarId(_siguienteAtributoId++);
        _atributosMontura.Add(atributo);
        return Task.CompletedTask;
    }

    public Task AgregarAtributoLenteContactoAsync(
        AtributoLenteContacto atributo, CancellationToken ct = default)
    {
        atributo.AsignarId(_siguienteAtributoId++);
        _atributosLenteContacto.Add(atributo);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Conflicto de unicidad.");
        }

        if (SimularFalloAlGuardarRelacionados && _guardados >= 1)
        {
            throw new ReglaDeDominioException("Fallo simulado al guardar relacionados.");
        }

        _guardados++;
        return Task.CompletedTask;
    }

    public void Limpiar()
    {
        _productos.Clear();
        _asociaciones.Clear();
        _atributosLuna.Clear();
        _atributosMontura.Clear();
        _atributosLenteContacto.Clear();
        _guardados = 0;
    }
}
