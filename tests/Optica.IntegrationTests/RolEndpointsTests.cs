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
public class RolEndpointsTests
{
    private static long _contadorRuc = 70000000000;

    private readonly PostgresApiFixture _fixture;

    public RolEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record RolRequest(string Nombre, string? Descripcion);

    private sealed record RolResponse(
        int Id, int OrganizacionId, string Nombre, string? Descripcion, bool Activo, DateTimeOffset FechaCreacion);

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

    private static string Ruta(int organizacionId) => $"/api/organizaciones/{organizacionId}/roles";

    private static RolRequest Solicitud(string nombre = "Administrador") => new(nombre, "Acceso total");

    private static async Task<RolResponse> CrearRolAsync(HttpClient client, int organizacionId, RolRequest solicitud)
    {
        var response = await client.PostAsJsonAsync(Ruta(organizacionId), solicitud);
        response.EnsureSuccessStatusCode();

        var creado = await response.Content.ReadFromJsonAsync<RolResponse>();
        return creado!;
    }

    [PostgresFact]
    public async Task Post_CreaRolYPersisteEnPostgres()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var creado = await response.Content.ReadFromJsonAsync<RolResponse>();
        Assert.NotNull(creado);
        Assert.True(creado!.Id > 0);
        Assert.Equal(organizacionId, creado.OrganizacionId);
        Assert.Equal("Administrador", creado.Nombre);
        Assert.True(creado.Activo);

        var obtenido = await client.GetFromJsonAsync<RolResponse>($"{Ruta(organizacionId)}/{creado.Id}");
        Assert.NotNull(obtenido);
        Assert.Equal("Administrador", obtenido!.Nombre);
    }

    [PostgresFact]
    public async Task Get_ListaRolesDeLaOrganizacion()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        await CrearRolAsync(client, organizacionA, Solicitud("Administrador"));
        await CrearRolAsync(client, organizacionB, Solicitud("Supervisor"));

        var roles = await client.GetFromJsonAsync<List<RolResponse>>(Ruta(organizacionA));

        Assert.Single(roles!);
        Assert.Equal("Administrador", roles![0].Nombre);
    }

    [PostgresFact]
    public async Task Put_EditaRol()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var creado = await CrearRolAsync(client, organizacionId, Solicitud());

        var response = await client.PutAsJsonAsync($"{Ruta(organizacionId)}/{creado.Id}", new RolRequest("Supervisor", null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<RolResponse>();
        Assert.Equal("Supervisor", editado!.Nombre);
        Assert.Null(editado.Descripcion);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var creado = await CrearRolAsync(client, organizacionId, Solicitud());

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<RolResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<RolResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        await CrearRolAsync(client, organizacionId, Solicitud("Administrador"));

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud("  ADMINISTRADOR  "));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_MismoNombreEnOtrasOrganizaciones_EsPermitido()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        await CrearRolAsync(client, organizacionA, Solicitud("Administrador"));

        var response = await client.PostAsJsonAsync(Ruta(organizacionB), Solicitud("Administrador"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConOrganizacionInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta(99999999), Solicitud());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_RolInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);

        var response = await client.GetAsync($"{Ruta(organizacionId)}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_RolDeOtraOrganizacion_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var rol = await CrearRolAsync(client, organizacionA, Solicitud());

        var response = await client.GetAsync($"{Ruta(organizacionB)}/{rol.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Desactivar_RolDeOtraOrganizacion_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var rol = await CrearRolAsync(client, organizacionA, Solicitud());

        var response = await client.PatchAsync($"{Ruta(organizacionB)}/{rol.Id}/desactivar", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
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

        db.Roles.Add(Rol.Crear(99999999, "Administrador", null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
