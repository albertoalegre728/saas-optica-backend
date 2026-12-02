using Microsoft.EntityFrameworkCore;
using Npgsql;
using Optica.Application.Common.Exceptions;
using Optica.Application.Productos;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;
using Optica.Infrastructure.Persistence;

namespace Optica.Infrastructure.Repositories;

public class ProductoRepository : IProductoRepository
{
    private readonly AppDbContext _contexto;

    public ProductoRepository(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<bool> ExisteCodigoAsync(
        string codigo, int organizacionCreadoraId, CancellationToken ct = default)
    {
        return await _contexto.Productos.AnyAsync(
            p => p.Codigo == codigo && p.IdOrganizacionCreadora == organizacionCreadoraId, ct);
    }

    public async Task<Producto?> ObtenerPorIdAsync(
        int id, CancellationToken ct = default)
    {
        return await _contexto.Productos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == id, ct);
    }

    public async Task<decimal?> ObtenerPrecioCompraAsync(
        int organizacionId, int productoId, CancellationToken ct = default)
    {
        return await _contexto.OrganizacionProductos
            .Where(op => op.OrganizacionId == organizacionId && op.ProductoId == productoId)
            .Select(op => (decimal?)op.PrecioCompra)
            .FirstOrDefaultAsync(ct);
    }

    public async Task<Producto?> ObtenerDisponibleEnOrganizacionAsync(
        int organizacionId, int productoId, CancellationToken ct = default)
    {
        var producto = await _contexto.Productos
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == productoId && p.Activo, ct);

        if (producto is null)
        {
            return null;
        }

        if (producto.IdOrganizacionCreadora is not null &&
            producto.IdOrganizacionCreadora != organizacionId)
        {
            return null;
        }

        var asociado = await _contexto.OrganizacionProductos.AnyAsync(
            op => op.OrganizacionId == organizacionId && op.ProductoId == productoId, ct);

        return asociado ? producto : null;
    }

    public async Task AgregarProductoAsync(Producto producto, CancellationToken ct = default)
    {
        await _contexto.Productos.AddAsync(producto, ct);
    }

    public async Task AgregarOrganizacionProductoAsync(
        OrganizacionProducto asociacion, CancellationToken ct = default)
    {
        await _contexto.OrganizacionProductos.AddAsync(asociacion, ct);
    }

    public async Task AgregarAtributoLunaAsync(AtributoLuna atributo, CancellationToken ct = default)
    {
        await _contexto.AtributosLuna.AddAsync(atributo, ct);
    }

    public async Task AgregarAtributoMonturaAsync(
        AtributoMontura atributo, CancellationToken ct = default)
    {
        await _contexto.AtributosMontura.AddAsync(atributo, ct);
    }

    public async Task AgregarAtributoLenteContactoAsync(
        AtributoLenteContacto atributo, CancellationToken ct = default)
    {
        await _contexto.AtributosLenteContacto.AddAsync(atributo, ct);
    }

    public async Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        try
        {
            await _contexto.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (EsViolacionDeUnicidad(ex))
        {
            throw new ConflictoException(
                "Ya existe un producto con el mismo código en la organización.");
        }
        catch (DbUpdateException ex) when (EsViolacionDeClaveForanea(ex))
        {
            throw new ReglaDeDominioException(
                "Una referencia del producto ya no es válida.");
        }
    }

    private static bool EsViolacionDeUnicidad(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23505" };
    }

    private static bool EsViolacionDeClaveForanea(DbUpdateException ex)
    {
        return ex.InnerException is PostgresException { SqlState: "23503" };
    }
}
