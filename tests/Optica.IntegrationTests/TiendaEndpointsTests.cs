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
public class TiendaEndpointsTests
{
    private static long _contadorRuc = 50000000000;

    private readonly PostgresApiFixture _fixture;

    public TiendaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record TiendaRequest(string Nombre, string Direccion, string? Telefono, string? Celular);

    private sealed record TiendaResponse(
        int Id, int OrganizacionId, string Nombre, string Direccion,
        string? Telefono, string? Celular, bool Activo, DateTimeOffset FechaCreacion);

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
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

    private static string Ruta(int organizacionId) => $"/api/organizaciones/{organizacionId}/tiendas";

    private static TiendaRequest Solicitud(string nombre = "Piura Centro")
        => new(nombre, "Av. Grau 123", "073300000", "999888777");

    private Task<HttpClient> CrearClienteHttpOrganizacionAsync(int organizacionId)
    {
        var token = _fixture.CrearTokenOrganizacion(organizacionId);
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Task.FromResult(client);
    }

    private static async Task<TiendaResponse> CrearTiendaAsync(
        HttpClient client, int organizacionId, TiendaRequest solicitud)
    {
        var response = await client.PostAsJsonAsync(Ruta(organizacionId), solicitud);
        response.EnsureSuccessStatusCode();

        var creada = await response.Content.ReadFromJsonAsync<TiendaResponse>();
        return creada!;
    }

    [PostgresFact]
    public async Task Post_CreaTiendaYPersisteEnPostgres()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var creada = await response.Content.ReadFromJsonAsync<TiendaResponse>();
        Assert.NotNull(creada);
        Assert.True(creada!.Id > 0);
        Assert.Equal(organizacionId, creada.OrganizacionId);
        Assert.Equal("Piura Centro", creada.Nombre);
        Assert.True(creada.Activo);

        var obtenida = await client.GetFromJsonAsync<TiendaResponse>($"{Ruta(organizacionId)}/{creada.Id}");
        Assert.NotNull(obtenida);
        Assert.Equal("Piura Centro", obtenida!.Nombre);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var activa = await CrearTiendaAsync(client, organizacionId, Solicitud("Piura Centro"));
        var aDesactivar = await CrearTiendaAsync(client, organizacionId, Solicitud("Piura Open Plaza"));

        var desactivar = await client.PatchAsync($"{Ruta(organizacionId)}/{aDesactivar.Id}/desactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var activas = await client.GetFromJsonAsync<List<TiendaResponse>>($"{Ruta(organizacionId)}?activo=true");
        Assert.Contains(activas!, t => t.Id == activa.Id);
        Assert.DoesNotContain(activas!, t => t.Id == aDesactivar.Id);

        var inactivas = await client.GetFromJsonAsync<List<TiendaResponse>>($"{Ruta(organizacionId)}?activo=false");
        Assert.Contains(inactivas!, t => t.Id == aDesactivar.Id);
    }

    [PostgresFact]
    public async Task Put_EditaTienda()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creada = await CrearTiendaAsync(client, organizacionId, Solicitud());

        var response = await client.PutAsJsonAsync(
            $"{Ruta(organizacionId)}/{creada.Id}",
            new TiendaRequest("Piura Open Plaza", "Nueva Dirección", null, null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editada = await response.Content.ReadFromJsonAsync<TiendaResponse>();
        Assert.Equal("Piura Open Plaza", editada!.Nombre);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creada = await CrearTiendaAsync(client, organizacionId, Solicitud());

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/{creada.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<TiendaResponse>($"{Ruta(organizacionId)}/{creada.Id}"))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/{creada.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<TiendaResponse>($"{Ruta(organizacionId)}/{creada.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoCaseInsensitive_Devuelve409()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        await CrearTiendaAsync(client, organizacionId, Solicitud("Piura Centro"));

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud("  piura centro  "));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_MismoNombreEnOtrasOrganizaciones_EsPermitido()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var clientB = await CrearClienteHttpOrganizacionAsync(organizacionB);
        await CrearTiendaAsync(clientA, organizacionA, Solicitud("Piura Centro"));

        var response = await clientB.PostAsJsonAsync(Ruta(organizacionB), Solicitud("Piura Centro"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConOrganizacionInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpOrganizacionAsync(99999999);

        var response = await client.PostAsJsonAsync(Ruta(99999999), Solicitud());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_TiendaInexistente_Devuelve404()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        var response = await client.GetAsync($"{Ruta(organizacionId)}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_TiendaDeOtraOrganizacion_Devuelve403()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var tienda = await CrearTiendaAsync(clientA, organizacionA, Solicitud());

        var response = await clientA.GetAsync($"{Ruta(organizacionB)}/{tienda.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync(Ruta(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenInvalido_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

        var response = await client.GetAsync(Ruta(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenExpirado_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenExpirado(_fixture.UsuarioActivoId));

        var response = await client.GetAsync(Ruta(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task ForeignKey_OrganizacionInexistente_FallaEnPostgres()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Tiendas.Add(Tienda.Crear(99999999, "Piura Centro", "Dirección", null, null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
