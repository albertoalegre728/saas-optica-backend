using System.Text.Json.Serialization;
using Optica.Api.Dev;
using Optica.Api.Middleware;
using Microsoft.AspNetCore.Authorization;
using Optica.Api.Security;
using Optica.Application.Authentication;
using Optica.Application.CausasMovimiento;
using Optica.Application.Clientes;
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
using Optica.Application.PlatformAuthentication;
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
using Optica.Infrastructure;
using Optica.Infrastructure.Authentication;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var connectionString = builder.Configuration.GetConnectionString("Optica")
    ?? throw new InvalidOperationException("No se configuró la cadena de conexión 'Optica'.");

builder.Services.AddInfrastructure(connectionString);
builder.Services.AddPlatformAuthentication(builder.Configuration);

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("Platform", policy => policy.RequireClaim("scope", "platform"));
    options.AddPolicy("Organizacion", policy =>
        policy.Requirements.Add(new OrganizacionScopeRequirement()));
});
builder.Services.AddSingleton<IAuthorizationHandler, OrganizacionScopeHandler>();

builder.Services.AddScoped<OcupacionService>();
builder.Services.AddScoped<PlatformUserService>();
builder.Services.AddScoped<PlatformAuthenticationService>();
builder.Services.AddScoped<OrganizacionAuthenticationService>();
builder.Services.AddScoped<TiendaSeleccionService>();
builder.Services.AddScoped<UsuarioTiendaService>();
builder.Services.AddScoped<UbicacionInventarioService>();
builder.Services.AddScoped<CausaMovimientoService>();
builder.Services.AddScoped<MovimientoService>();
builder.Services.AddScoped<MedioPagoService>();
builder.Services.AddScoped<MedioPagoSeeder>();
builder.Services.AddScoped<SesionCajaService>();
builder.Services.AddScoped<MotivoAnulacionVentaService>();
builder.Services.AddScoped<CorrelativoVentaService>();
builder.Services.AddScoped<VentaService>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IUsuarioContext, HttpUsuarioContext>();
builder.Services.AddScoped<OrganizacionService>();
builder.Services.AddScoped<ContactoOrganizacionService>();
builder.Services.AddScoped<ClienteService>();
builder.Services.AddScoped<TiendaService>();
builder.Services.AddScoped<EmpresaFiscalService>();
builder.Services.AddScoped<RolService>();
builder.Services.AddScoped<UsuarioService>();
builder.Services.AddScoped<UsuarioRolService>();
builder.Services.AddScoped<TrabajadorService>();
builder.Services.AddScoped<TrabajadorTiendaService>();
builder.Services.AddScoped<ProfesionalSaludService>();
builder.Services.AddScoped<ProveedorService>();
builder.Services.AddScoped<LaboratorioService>();
builder.Services.AddScoped<FamiliaService>();
builder.Services.AddScoped<TipoUsoService>();
builder.Services.AddScoped<FocalidadLunaService>();
builder.Services.AddScoped<TecnologiaLunaService>();
builder.Services.AddScoped<MaterialLunaService>();
builder.Services.AddScoped<IndiceRefraccionService>();
builder.Services.AddScoped<TratamientoLunaService>();
builder.Services.AddScoped<MarcaMonturaService>();
builder.Services.AddScoped<ModeloMonturaService>();
builder.Services.AddScoped<DisenoMonturaService>();
builder.Services.AddScoped<DisenoLunaService>();
builder.Services.AddScoped<ProductoService>();

var app = builder.Build();

if (args.Contains(PlatformUserSeeder.Comando))
{
    Environment.ExitCode = await PlatformUserSeeder.EjecutarAsync(app);
    return;
}

if (args.Contains(MedioPagoSeederCommand.Comando))
{
    Environment.ExitCode = await MedioPagoSeederCommand.EjecutarAsync(app);
    return;
}

app.UseMiddleware<ManejadorErroresMiddleware>();

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
