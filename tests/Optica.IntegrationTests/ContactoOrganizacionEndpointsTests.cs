using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class ContactoOrganizacionEndpointsTests
{
    private static long _contadorRuc = 30000000000;
    private static long _contadorDni = 10000000;

    private readonly PostgresApiFixture _fixture;

    public ContactoOrganizacionEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoDni() => (Interlocked.Increment(ref _contadorDni) % 100000000).ToString("D8");

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record ContactoRequest(
        string Nombres, string ApellidoPaterno, string ApellidoMaterno, string Dni,
        string? Email, string? Telefono, string? Celular, string? Cargo, bool EsPrincipal);

    private sealed record ContactoResponse(
        int Id, int OrganizacionId, string Nombres, string ApellidoPaterno, string ApellidoMaterno,
        string Dni, string? Email, string? Telefono, string? Celular, string? Cargo,
        bool EsPrincipal, bool Activo, DateTimeOffset FechaCreacion);

    private static ContactoRequest SolicitudContacto(string? dni = null, bool esPrincipal = false)
    {
        return new ContactoRequest(
            "Juan", "Pérez", "Gómez", dni ?? NuevoDni(),
            "juan@optica.test", "014567890", "987654321", "Gerente", esPrincipal);
    }

    private async Task<HttpClient> CrearClienteAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<int> CrearOrganizacionAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/platform/organizaciones",
            new OrganizacionRequest(NuevoRuc(), "Óptica Central S.A.C.", "Av. Siempre Viva 123", null, null));
        response.EnsureSuccessStatusCode();

        var creada = await response.Content.ReadFromJsonAsync<OrganizacionIdResponse>();
        return creada!.Id;
    }

    private sealed record OrganizacionIdResponse(int Id);

    [PostgresFact]
    public async Task Post_CreaContactoYPersisteEnPostgres()
    {
        var client = await CrearClienteAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var dni = NuevoDni();

        var response = await client.PostAsJsonAsync(
            $"/api/platform/organizaciones/{organizacionId}/contactos", SolicitudContacto(dni));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var creado = await response.Content.ReadFromJsonAsync<ContactoResponse>();
        Assert.NotNull(creado);
        Assert.True(creado!.Id > 0);
        Assert.Equal(organizacionId, creado.OrganizacionId);
        Assert.Equal(dni, creado.Dni);
        Assert.True(creado.Activo);
        Assert.NotEqual(default, creado.FechaCreacion);

        var obtenido = await client.GetFromJsonAsync<ContactoResponse>(
            $"/api/platform/organizaciones/{organizacionId}/contactos/{creado.Id}");
        Assert.NotNull(obtenido);
        Assert.Equal(dni, obtenido!.Dni);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var client = await CrearClienteAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var activo = await CrearContactoAsync(client, organizacionId);
        var aDesactivar = await CrearContactoAsync(client, organizacionId);

        var desactivar = await client.PatchAsync(
            $"/api/platform/organizaciones/{organizacionId}/contactos/{aDesactivar.Id}/desactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var activos = await client.GetFromJsonAsync<List<ContactoResponse>>(
            $"/api/platform/organizaciones/{organizacionId}/contactos?activo=true");
        Assert.Contains(activos!, c => c.Id == activo.Id);
        Assert.DoesNotContain(activos!, c => c.Id == aDesactivar.Id);
    }

    [PostgresFact]
    public async Task Put_EditaContacto()
    {
        var client = await CrearClienteAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var creado = await CrearContactoAsync(client, organizacionId);

        var response = await client.PutAsJsonAsync(
            $"/api/platform/organizaciones/{organizacionId}/contactos/{creado.Id}",
            new ContactoRequest("María", "López", "Díaz", creado.Dni, null, null, null, "Jefa", false));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<ContactoResponse>();
        Assert.Equal("María", editado!.Nombres);
        Assert.Equal("Jefa", editado.Cargo);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var client = await CrearClienteAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var creado = await CrearContactoAsync(client, organizacionId);

        var desactivar = await client.PatchAsync(
            $"/api/platform/organizaciones/{organizacionId}/contactos/{creado.Id}/desactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var inactivo = await client.GetFromJsonAsync<ContactoResponse>(
            $"/api/platform/organizaciones/{organizacionId}/contactos/{creado.Id}");
        Assert.False(inactivo!.Activo);

        var reactivar = await client.PatchAsync(
            $"/api/platform/organizaciones/{organizacionId}/contactos/{creado.Id}/reactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, reactivar.StatusCode);

        var reactivado = await client.GetFromJsonAsync<ContactoResponse>(
            $"/api/platform/organizaciones/{organizacionId}/contactos/{creado.Id}");
        Assert.True(reactivado!.Activo);
    }

    [PostgresFact]
    public async Task Post_ContactoPrincipal_DesplazaAlPrincipalAnterior()
    {
        var client = await CrearClienteAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var primero = await CrearContactoAsync(client, organizacionId, esPrincipal: true);
        var segundo = await CrearContactoAsync(client, organizacionId, esPrincipal: true);

        var principal = await client.GetFromJsonAsync<List<ContactoResponse>>(
            $"/api/platform/organizaciones/{organizacionId}/contactos");
        var principalesActivos = principal!.Where(c => c.EsPrincipal && c.Activo).ToList();

        Assert.Single(principalesActivos);
        Assert.Equal(segundo.Id, principalesActivos[0].Id);
        Assert.DoesNotContain(principal!, c => c.Id == primero.Id && c.EsPrincipal);
    }

    [PostgresFact]
    public async Task Post_ConOrganizacionInexistente_Devuelve404()
    {
        var client = await CrearClienteAutenticadoAsync();

        var response = await client.PostAsJsonAsync(
            "/api/platform/organizaciones/99999999/contactos", SolicitudContacto());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ContactoInexistente_Devuelve404()
    {
        var client = await CrearClienteAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);

        var response = await client.GetAsync(
            $"/api/platform/organizaciones/{organizacionId}/contactos/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ContactoDeOtraOrganizacion_Devuelve404()
    {
        var client = await CrearClienteAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var contacto = await CrearContactoAsync(client, organizacionA);

        var response = await client.GetAsync(
            $"/api/platform/organizaciones/{organizacionB}/contactos/{contacto.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConDniInvalido_Devuelve400()
    {
        var client = await CrearClienteAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/platform/organizaciones/{organizacionId}/contactos", SolicitudContacto("123"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync("/api/platform/organizaciones/1/contactos");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenInvalido_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

        var response = await client.GetAsync("/api/platform/organizaciones/1/contactos");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenExpirado_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenExpirado(_fixture.UsuarioActivoId));

        var response = await client.GetAsync("/api/platform/organizaciones/1/contactos");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task ForeignKey_ContactoConOrganizacionInexistente_FallaEnPostgres()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.ContactosOrganizacion.Add(ContactoOrganizacion.Crear(
            99999999, "Juan", "Pérez", "Gómez", NuevoDni(), null, null, null, null, false, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    private static async Task<ContactoResponse> CrearContactoAsync(
        HttpClient client, int organizacionId, bool esPrincipal = false)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/platform/organizaciones/{organizacionId}/contactos", SolicitudContacto(esPrincipal: esPrincipal));
        response.EnsureSuccessStatusCode();

        var creado = await response.Content.ReadFromJsonAsync<ContactoResponse>();
        return creado!;
    }
}
