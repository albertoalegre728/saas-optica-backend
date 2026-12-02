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
public class OrganizacionEndpointsTests
{
    private const string RutaBase = "/api/platform/organizaciones";

    private static long _contadorRuc = 20000000000;

    private readonly PostgresApiFixture _fixture;

    public OrganizacionEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionResponse(
        int Id, string Ruc, string RazonSocial, string Direccion,
        string? Telefono, string? Celular, bool Activo, DateTimeOffset FechaCreacion);

    private static OrganizacionRequest SolicitudValida(string ruc)
        => new(ruc, "Óptica Central S.A.C.", "Av. Siempre Viva 123", "999888777", null);

    private async Task<HttpClient> CrearClienteAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<OrganizacionResponse> CrearOrganizacionAsync(HttpClient client, string? ruc = null)
    {
        var response = await client.PostAsJsonAsync(RutaBase, SolicitudValida(ruc ?? NuevoRuc()));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var creada = await response.Content.ReadFromJsonAsync<OrganizacionResponse>();
        Assert.NotNull(creada);
        return creada!;
    }

    [PostgresFact]
    public async Task Post_CreaOrganizacionYPersisteEnPostgres()
    {
        var client = await CrearClienteAutenticadoAsync();
        var ruc = NuevoRuc();

        var response = await client.PostAsJsonAsync(RutaBase, SolicitudValida(ruc));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var creada = await response.Content.ReadFromJsonAsync<OrganizacionResponse>();
        Assert.NotNull(creada);
        Assert.True(creada!.Id > 0);
        Assert.Equal(ruc, creada.Ruc);
        Assert.True(creada.Activo);
        Assert.NotEqual(default, creada.FechaCreacion);

        var obtenida = await client.GetFromJsonAsync<OrganizacionResponse>($"{RutaBase}/{creada.Id}");
        Assert.NotNull(obtenida);
        Assert.Equal(ruc, obtenida!.Ruc);
        Assert.Equal("Óptica Central S.A.C.", obtenida.RazonSocial);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClienteAutenticadoAsync();

        var response = await client.GetAsync($"{RutaBase}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var client = await CrearClienteAutenticadoAsync();
        var activa = await CrearOrganizacionAsync(client);
        var aDesactivar = await CrearOrganizacionAsync(client);

        var desactivar = await client.PatchAsync($"{RutaBase}/{aDesactivar.Id}/desactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var todas = await client.GetFromJsonAsync<List<OrganizacionResponse>>(RutaBase);
        Assert.Contains(todas!, o => o.Id == activa.Id);
        Assert.Contains(todas!, o => o.Id == aDesactivar.Id);

        var activas = await client.GetFromJsonAsync<List<OrganizacionResponse>>($"{RutaBase}?activo=true");
        Assert.Contains(activas!, o => o.Id == activa.Id);
        Assert.DoesNotContain(activas!, o => o.Id == aDesactivar.Id);

        var inactivas = await client.GetFromJsonAsync<List<OrganizacionResponse>>($"{RutaBase}?activo=false");
        Assert.Contains(inactivas!, o => o.Id == aDesactivar.Id);
        Assert.DoesNotContain(inactivas!, o => o.Id == activa.Id);
    }

    [PostgresFact]
    public async Task Put_EditaOrganizacion()
    {
        var client = await CrearClienteAutenticadoAsync();
        var creada = await CrearOrganizacionAsync(client);
        var nuevoRuc = NuevoRuc();

        var response = await client.PutAsJsonAsync(
            $"{RutaBase}/{creada.Id}",
            new OrganizacionRequest(nuevoRuc, "Razón Editada", "Dirección Editada", null, "988777666"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editada = await response.Content.ReadFromJsonAsync<OrganizacionResponse>();
        Assert.Equal(nuevoRuc, editada!.Ruc);
        Assert.Equal("Razón Editada", editada.RazonSocial);
        Assert.Equal("988777666", editada.Celular);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var client = await CrearClienteAutenticadoAsync();
        var creada = await CrearOrganizacionAsync(client);

        var desactivar = await client.PatchAsync($"{RutaBase}/{creada.Id}/desactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var inactiva = await client.GetFromJsonAsync<OrganizacionResponse>($"{RutaBase}/{creada.Id}");
        Assert.False(inactiva!.Activo);

        var reactivar = await client.PatchAsync($"{RutaBase}/{creada.Id}/reactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, reactivar.StatusCode);

        var reactivada = await client.GetFromJsonAsync<OrganizacionResponse>($"{RutaBase}/{creada.Id}");
        Assert.True(reactivada!.Activo);
    }

    [PostgresFact]
    public async Task Post_ConRucDuplicado_Devuelve409()
    {
        var client = await CrearClienteAutenticadoAsync();
        var ruc = NuevoRuc();
        await CrearOrganizacionAsync(client, ruc);

        var response = await client.PostAsJsonAsync(RutaBase, SolicitudValida(ruc));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConRucInvalido_Devuelve400()
    {
        var client = await CrearClienteAutenticadoAsync();

        var response = await client.PostAsJsonAsync(
            RutaBase, new OrganizacionRequest("123", "Óptica", "Dirección", null, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync(RutaBase);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenInvalido_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

        var response = await client.GetAsync(RutaBase);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenExpirado_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenExpirado(_fixture.UsuarioActivoId));

        var response = await client.GetAsync(RutaBase);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task RestriccionUnicaDeRuc_EstaEnPostgres()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ruc = NuevoRuc();

        db.Organizaciones.Add(Organizacion.Crear(ruc, "Org A", "Dir", null, null, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();

        db.Organizaciones.Add(Organizacion.Crear(ruc, "Org B", "Dir", null, null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
