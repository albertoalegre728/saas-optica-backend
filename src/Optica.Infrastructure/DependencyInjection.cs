using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Application.CausasMovimiento;
using Optica.Application.Clientes;
using Optica.Application.Common;
using Optica.Application.ContactosOrganizacion;
using Optica.Application.CorrelativosVenta;
using Optica.Application.DisenosLuna;
using Optica.Application.DisenosMontura;
using Optica.Application.EmpresasFiscales;
using Optica.Application.Familias;
using Optica.Application.FocalidadesLuna;
using Optica.Application.IndicesRefraccion;
using Optica.Application.Laboratorios;
using Optica.Application.MarcasMontura;
using Optica.Application.MaterialesLuna;
using Optica.Application.MediosPago;
using Optica.Application.ModelosMontura;
using Optica.Application.MotivosAnulacionVenta;
using Optica.Application.Movimientos;
using Optica.Application.Ocupaciones;
using Optica.Application.Organizaciones;
using Optica.Application.PlatformUsers;
using Optica.Application.Productos;
using Optica.Application.ProfesionalesSalud;
using Optica.Application.Proveedores;
using Optica.Application.Roles;
using Optica.Application.SesionesCaja;
using Optica.Application.TecnologiasLuna;
using Optica.Application.Tiendas;
using Optica.Application.TratamientosLuna;
using Optica.Application.TiposUso;
using Optica.Application.Trabajadores;
using Optica.Application.TrabajadorTiendas;
using Optica.Application.UbicacionesInventario;
using Optica.Application.UsuarioRoles;
using Optica.Application.Usuarios;
using Optica.Application.UsuarioTiendas;
using Optica.Application.Ventas;
using Optica.Infrastructure.Persistence;
using Optica.Infrastructure.Repositories;
using Optica.Infrastructure.Security;

namespace Optica.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, string connectionString)
    {
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IOcupacionRepository, OcupacionRepository>();
        services.AddScoped<IPlatformUserRepository, PlatformUserRepository>();
        services.AddScoped<IOrganizacionRepository, OrganizacionRepository>();
        services.AddScoped<IContactoOrganizacionRepository, ContactoOrganizacionRepository>();
        services.AddScoped<IClienteRepository, ClienteRepository>();
        services.AddScoped<ITiendaRepository, TiendaRepository>();
        services.AddScoped<IEmpresaFiscalRepository, EmpresaFiscalRepository>();
        services.AddScoped<IRolRepository, RolRepository>();
        services.AddScoped<IUsuarioRepository, UsuarioRepository>();
        services.AddScoped<IUsuarioRolRepository, UsuarioRolRepository>();
        services.AddScoped<IUsuarioTiendaRepository, UsuarioTiendaRepository>();
        services.AddScoped<IUbicacionInventarioRepository, UbicacionInventarioRepository>();
        services.AddScoped<ICausaMovimientoRepository, CausaMovimientoRepository>();
        services.AddScoped<IMovimientoRepository, MovimientoRepository>();
        services.AddScoped<IInventarioRepository, InventarioRepository>();
        services.AddScoped<IMedioPagoRepository, MedioPagoRepository>();
        services.AddScoped<ISesionCajaRepository, SesionCajaRepository>();
        services.AddScoped<IMotivoAnulacionVentaRepository, MotivoAnulacionVentaRepository>();
        services.AddScoped<ICorrelativoVentaRepository, CorrelativoVentaRepository>();
        services.AddScoped<IVentaRepository, VentaRepository>();
        services.AddScoped<ITrabajadorRepository, TrabajadorRepository>();
        services.AddScoped<ITrabajadorTiendaRepository, TrabajadorTiendaRepository>();
        services.AddScoped<IProfesionalSaludRepository, ProfesionalSaludRepository>();
        services.AddScoped<IProveedorRepository, ProveedorRepository>();
        services.AddScoped<IOrganizacionProveedorRepository, OrganizacionProveedorRepository>();
        services.AddScoped<ILaboratorioRepository, LaboratorioRepository>();
        services.AddScoped<IFamiliaRepository, FamiliaRepository>();
        services.AddScoped<ITipoUsoRepository, TipoUsoRepository>();
        services.AddScoped<IFocalidadLunaRepository, FocalidadLunaRepository>();
        services.AddScoped<ITecnologiaLunaRepository, TecnologiaLunaRepository>();
        services.AddScoped<IMaterialLunaRepository, MaterialLunaRepository>();
        services.AddScoped<IIndiceRefraccionRepository, IndiceRefraccionRepository>();
        services.AddScoped<ITratamientoLunaRepository, TratamientoLunaRepository>();
        services.AddScoped<IMarcaMonturaRepository, MarcaMonturaRepository>();
        services.AddScoped<IModeloMonturaRepository, ModeloMonturaRepository>();
        services.AddScoped<IDisenoMonturaRepository, DisenoMonturaRepository>();
        services.AddScoped<IDisenoLunaRepository, DisenoLunaRepository>();
        services.AddScoped<IProductoRepository, ProductoRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddSingleton<IPasswordHasher, PasswordHasher>();

        return services;
    }
}
