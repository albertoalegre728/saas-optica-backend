using Microsoft.EntityFrameworkCore;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Ocupacion> Ocupaciones => Set<Ocupacion>();

    public DbSet<PlatformUser> PlatformUsers => Set<PlatformUser>();

    public DbSet<Organizacion> Organizaciones => Set<Organizacion>();

    public DbSet<ContactoOrganizacion> ContactosOrganizacion => Set<ContactoOrganizacion>();

    public DbSet<Cliente> Clientes => Set<Cliente>();

    public DbSet<Tienda> Tiendas => Set<Tienda>();

    public DbSet<EmpresaFiscal> EmpresasFiscales => Set<EmpresaFiscal>();

    public DbSet<Rol> Roles => Set<Rol>();

    public DbSet<Usuario> Usuarios => Set<Usuario>();

    public DbSet<UsuarioRol> UsuarioRoles => Set<UsuarioRol>();

    public DbSet<UsuarioTienda> UsuarioTiendas => Set<UsuarioTienda>();

    public DbSet<Trabajador> Trabajadores => Set<Trabajador>();

    public DbSet<TrabajadorTienda> TrabajadorTiendas => Set<TrabajadorTienda>();

    public DbSet<ProfesionalSalud> ProfesionalesSalud => Set<ProfesionalSalud>();

    public DbSet<Proveedor> Proveedores => Set<Proveedor>();

    public DbSet<OrganizacionProveedor> OrganizacionProveedores => Set<OrganizacionProveedor>();

    public DbSet<Laboratorio> Laboratorios => Set<Laboratorio>();

    public DbSet<Familia> Familias => Set<Familia>();

    public DbSet<TipoUso> TiposUso => Set<TipoUso>();

    public DbSet<FocalidadLuna> FocalidadesLuna => Set<FocalidadLuna>();

    public DbSet<TecnologiaLuna> TecnologiasLuna => Set<TecnologiaLuna>();

    public DbSet<MaterialLuna> MaterialesLuna => Set<MaterialLuna>();

    public DbSet<IndiceRefraccion> IndicesRefraccion => Set<IndiceRefraccion>();

    public DbSet<TratamientoLuna> TratamientosLuna => Set<TratamientoLuna>();

    public DbSet<MarcaMontura> MarcasMontura => Set<MarcaMontura>();

    public DbSet<ModeloMontura> ModelosMontura => Set<ModeloMontura>();

    public DbSet<DisenoMontura> DisenosMontura => Set<DisenoMontura>();

    public DbSet<DisenoLuna> DisenosLuna => Set<DisenoLuna>();

    public DbSet<Producto> Productos => Set<Producto>();

    public DbSet<OrganizacionProducto> OrganizacionProductos => Set<OrganizacionProducto>();

    public DbSet<AtributoLuna> AtributosLuna => Set<AtributoLuna>();

    public DbSet<AtributoMontura> AtributosMontura => Set<AtributoMontura>();

    public DbSet<AtributoLenteContacto> AtributosLenteContacto => Set<AtributoLenteContacto>();

    public DbSet<UbicacionInventario> UbicacionesInventario => Set<UbicacionInventario>();

    public DbSet<CausaMovimiento> CausasMovimiento => Set<CausaMovimiento>();

    public DbSet<Movimiento> Movimientos => Set<Movimiento>();

    public DbSet<MovimientoDetalle> MovimientoDetalles => Set<MovimientoDetalle>();

    public DbSet<Inventario> Inventarios => Set<Inventario>();

    public DbSet<MedioPago> MediosPago => Set<MedioPago>();

    public DbSet<SesionCaja> SesionCajas => Set<SesionCaja>();

    public DbSet<CierreCajaDetalle> CierreCajaDetalles => Set<CierreCajaDetalle>();

    public DbSet<MotivoAnulacionVenta> MotivosAnulacionVenta => Set<MotivoAnulacionVenta>();

    public DbSet<CorrelativoVenta> CorrelativosVenta => Set<CorrelativoVenta>();

    public DbSet<Venta> Ventas => Set<Venta>();

    public DbSet<DetalleVenta> DetalleVentas => Set<DetalleVenta>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        base.OnModelCreating(modelBuilder);
    }
}
