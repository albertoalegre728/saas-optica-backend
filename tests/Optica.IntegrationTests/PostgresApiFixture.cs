using System.IdentityModel.Tokens.Jwt;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Optica.Api.Controllers;
using Optica.Application.MediosPago;
using Optica.Application.PlatformUsers;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;

namespace Optica.IntegrationTests;

public sealed class PostgresApiFixture : IAsyncLifetime
{
    public const string Issuer = "optica-platform-integration";
    public const string Audience = "optica-platform-integration";
    public const string TestSecretKey = "integration-tests-secret-key-0123456789-abcdef";
    public const string Password = "Secret123!";
    public const string UsernameActivo = "admin";
    public const string UsernameInactivo = "inactivo";

    private WebApplicationFactory<PlatformAuthController>? _factory;

    public bool Disponible { get; private set; }

    public int UsuarioActivoId { get; private set; }

    public int UsuarioInactivoId { get; private set; }

    public WebApplicationFactory<PlatformAuthController> Factory =>
        _factory ?? throw new InvalidOperationException(
            "La infraestructura PostgreSQL no está disponible (falta OPTICA_TEST_POSTGRES).");

    public async Task InitializeAsync()
    {
        var connectionString = Environment.GetEnvironmentVariable(PostgresFactAttribute.EnvVar);

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Disponible = false;
            return;
        }

        Environment.SetEnvironmentVariable("ConnectionStrings__Optica", connectionString);
        Environment.SetEnvironmentVariable("Jwt__Issuer", Issuer);
        Environment.SetEnvironmentVariable("Jwt__Audience", Audience);
        Environment.SetEnvironmentVariable("Jwt__SecretKey", TestSecretKey);
        Environment.SetEnvironmentVariable("Jwt__ExpirationMinutes", "60");

        _factory = new WebApplicationFactory<PlatformAuthController>();

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.MigrateAsync();

        await db.PlatformUsers.ExecuteDeleteAsync();
        await db.DetalleVentas.ExecuteDeleteAsync();
        await db.Ventas.ExecuteDeleteAsync();
        await db.MotivosAnulacionVenta.ExecuteDeleteAsync();
        await db.CorrelativosVenta.ExecuteDeleteAsync();
        await db.CierreCajaDetalles.ExecuteDeleteAsync();
        await db.SesionCajas.ExecuteDeleteAsync();
        await db.MediosPago.ExecuteDeleteAsync();
        await db.MovimientoDetalles.ExecuteDeleteAsync();
        await db.Movimientos.ExecuteDeleteAsync();
        await db.Inventarios.ExecuteDeleteAsync();
        await db.CausasMovimiento.ExecuteDeleteAsync();
        await db.AtributosLuna.ExecuteDeleteAsync();
        await db.AtributosMontura.ExecuteDeleteAsync();
        await db.AtributosLenteContacto.ExecuteDeleteAsync();
        await db.OrganizacionProductos.ExecuteDeleteAsync();
        await db.Productos.ExecuteDeleteAsync();
        await db.DisenosLuna.ExecuteDeleteAsync();
        await db.Clientes.ExecuteDeleteAsync();
        await db.ContactosOrganizacion.ExecuteDeleteAsync();
        await db.OrganizacionProveedores.ExecuteDeleteAsync();
        await db.Laboratorios.ExecuteDeleteAsync();
        await db.Familias.ExecuteDeleteAsync();
        await db.TiposUso.ExecuteDeleteAsync();
        await db.FocalidadesLuna.ExecuteDeleteAsync();
        await db.TecnologiasLuna.ExecuteDeleteAsync();
        await db.MaterialesLuna.ExecuteDeleteAsync();
        await db.IndicesRefraccion.ExecuteDeleteAsync();
        await db.TratamientosLuna.ExecuteDeleteAsync();
        await db.ModelosMontura.ExecuteDeleteAsync();
        await db.MarcasMontura.ExecuteDeleteAsync();
        await db.DisenosMontura.ExecuteDeleteAsync();
        await db.Proveedores.ExecuteDeleteAsync();
        await db.ProfesionalesSalud.ExecuteDeleteAsync();
        await db.UsuarioTiendas.ExecuteDeleteAsync();
        await db.UbicacionesInventario.ExecuteDeleteAsync();
        await db.TrabajadorTiendas.ExecuteDeleteAsync();
        await db.Tiendas.ExecuteDeleteAsync();
        await db.EmpresasFiscales.ExecuteDeleteAsync();
        await db.UsuarioRoles.ExecuteDeleteAsync();
        await db.Trabajadores.ExecuteDeleteAsync();
        await db.Usuarios.ExecuteDeleteAsync();
        await db.Roles.ExecuteDeleteAsync();
        await db.Organizaciones.ExecuteDeleteAsync();

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        var activo = PlatformUser.Crear(
            UsernameActivo, "admin@optica-platform.test", hasher.Hashear(Password), "Administrador", DateTimeOffset.UtcNow);

        var inactivo = PlatformUser.Crear(
            UsernameInactivo, "inactivo@optica-platform.test", hasher.Hashear(Password), "Inactivo", DateTimeOffset.UtcNow);
        inactivo.Desactivar();

        db.PlatformUsers.Add(activo);
        db.PlatformUsers.Add(inactivo);
        await db.SaveChangesAsync();

        var medioPagoSeeder = scope.ServiceProvider.GetRequiredService<MedioPagoSeeder>();
        await medioPagoSeeder.SembrarAsync();

        UsuarioActivoId = activo.Id;
        UsuarioInactivoId = inactivo.Id;
        Disponible = true;
    }

    public Task DisposeAsync()
    {
        _factory?.Dispose();
        return Task.CompletedTask;
    }

    public HttpClient CreateClient() => Factory.CreateClient();

    public async Task<string> ObtenerTokenAccesoAsync()
    {
        var client = CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/platform/auth/login",
            new { username = UsernameActivo, password = Password });

        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadFromJsonAsync<TokenRespuesta>();
        return body!.AccessToken;
    }

    private sealed record TokenRespuesta(string AccessToken, int ExpiresIn);

    public string CrearTokenOrganizacion(int organizacionId, int usuarioId = 1)
    {
        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSecretKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
                new Claim("organizacion_id", organizacionId.ToString()),
                new Claim("scope", "organizacion")
            },
            notBefore: DateTime.UtcNow,
            expires: DateTime.UtcNow.AddMinutes(30),
            signingCredentials: credenciales);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    public string CrearTokenExpirado(int usuarioId)
    {
        var credenciales = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSecretKey)),
            SecurityAlgorithms.HmacSha256);

        var token = new JwtSecurityToken(
            issuer: Issuer,
            audience: Audience,
            claims: new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
                new Claim("scope", "platform")
            },
            notBefore: DateTime.UtcNow.AddMinutes(-120),
            expires: DateTime.UtcNow.AddMinutes(-60),
            signingCredentials: credenciales);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
