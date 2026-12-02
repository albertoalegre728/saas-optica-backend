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
public class UsuarioRolEndpointsTests
{
    private static long _contadorRuc = 90000000000;
    private static long _contadorDni = 40000000;

    private readonly PostgresApiFixture _fixture;

    public UsuarioRolEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoSufijo() => Interlocked.Increment(ref _contadorDni).ToString("D8");

    private sealed record OrganizacionRequest(string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record CrearUsuarioRequest(string Username, string Email, string Password, string Nombre);

    private sealed record UsuarioIdResponse(int Id);

    private sealed record CrearRolRequest(string Nombre, string? Descripcion);

    private sealed record RolIdResponse(int Id);

    private sealed record AsignarRolRequest(int RolId);

    private sealed record UsuarioRolResponse(int Id, int UsuarioId, int RolId, DateTimeOffset FechaCreacion);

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
        return (await response.Content.ReadFromJsonAsync<OrganizacionIdResponse>())!.Id;
    }

    private static async Task<int> CrearUsuarioAsync(HttpClient client, int organizacionId, bool activo = true)
    {
        var sufijo = NuevoSufijo();
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/usuarios",
            new CrearUsuarioRequest($"u{sufijo}", $"u{sufijo}@optica.test", "Secret123", "Nombre"));
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<UsuarioIdResponse>())!.Id;

        if (!activo)
        {
            var desactivar = await client.PatchAsync($"/api/organizaciones/{organizacionId}/usuarios/{id}/desactivar", null);
            desactivar.EnsureSuccessStatusCode();
        }

        return id;
    }

    private static async Task<int> CrearRolAsync(HttpClient client, int organizacionId, bool activo = true)
    {
        var sufijo = NuevoSufijo();
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/roles",
            new CrearRolRequest($"Rol{sufijo}", null));
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<RolIdResponse>())!.Id;

        if (!activo)
        {
            var desactivar = await client.PatchAsync($"/api/organizaciones/{organizacionId}/roles/{id}/desactivar", null);
            desactivar.EnsureSuccessStatusCode();
        }

        return id;
    }

    private static string RutaRolesDeUsuario(int organizacionId, int usuarioId)
        => $"/api/organizaciones/{organizacionId}/usuarios/{usuarioId}/roles";

    [PostgresFact]
    public async Task Post_AsignaRolYPersisteEnPostgres()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var usuarioId = await CrearUsuarioAsync(client, organizacionId);
        var rolId = await CrearRolAsync(client, organizacionId);

        var response = await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioId), new AsignarRolRequest(rolId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creada = await response.Content.ReadFromJsonAsync<UsuarioRolResponse>();
        Assert.NotNull(creada);
        Assert.Equal(usuarioId, creada!.UsuarioId);
        Assert.Equal(rolId, creada.RolId);
    }

    [PostgresFact]
    public async Task Post_NoExponePasswordHashNiDatosSensibles()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var usuarioId = await CrearUsuarioAsync(client, organizacionId);
        var rolId = await CrearRolAsync(client, organizacionId);

        var response = await client.PostAsJsonAsync(
            RutaRolesDeUsuario(organizacionId, usuarioId), new AsignarRolRequest(rolId));

        var crudo = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", crudo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", crudo, StringComparison.OrdinalIgnoreCase);
    }

    [PostgresFact]
    public async Task Post_AsignacionDuplicada_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var usuarioId = await CrearUsuarioAsync(client, organizacionId);
        var rolId = await CrearRolAsync(client, organizacionId);
        await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioId), new AsignarRolRequest(rolId));

        var response = await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioId), new AsignarRolRequest(rolId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConUsuarioInactivo_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var usuarioId = await CrearUsuarioAsync(client, organizacionId, activo: false);
        var rolId = await CrearRolAsync(client, organizacionId);

        var response = await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioId), new AsignarRolRequest(rolId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConRolInactivo_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var usuarioId = await CrearUsuarioAsync(client, organizacionId);
        var rolId = await CrearRolAsync(client, organizacionId, activo: false);

        var response = await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioId), new AsignarRolRequest(rolId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConRolDeOtraOrganizacion_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var usuarioId = await CrearUsuarioAsync(client, organizacionA);
        var rolId = await CrearRolAsync(client, organizacionB);

        var response = await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionA, usuarioId), new AsignarRolRequest(rolId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaRolesDeUsuarioFiltrandoEfectivos()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var usuarioId = await CrearUsuarioAsync(client, organizacionId);
        var rolActivo = await CrearRolAsync(client, organizacionId);
        var rolInactivo = await CrearRolAsync(client, organizacionId);
        await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioId), new AsignarRolRequest(rolActivo));
        await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioId), new AsignarRolRequest(rolInactivo));
        await client.PatchAsync($"/api/organizaciones/{organizacionId}/roles/{rolInactivo}/desactivar", null);

        var efectivos = await client.GetFromJsonAsync<List<UsuarioRolResponse>>(RutaRolesDeUsuario(organizacionId, usuarioId));
        var todos = await client.GetFromJsonAsync<List<UsuarioRolResponse>>($"{RutaRolesDeUsuario(organizacionId, usuarioId)}?incluirInactivos=true");

        Assert.Single(efectivos!);
        Assert.Equal(rolActivo, efectivos![0].RolId);
        Assert.Equal(2, todos!.Count);
    }

    [PostgresFact]
    public async Task Get_ListaUsuariosDeRol()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var usuarioA = await CrearUsuarioAsync(client, organizacionId);
        var usuarioB = await CrearUsuarioAsync(client, organizacionId);
        var rolId = await CrearRolAsync(client, organizacionId);
        await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioA), new AsignarRolRequest(rolId));
        await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioB), new AsignarRolRequest(rolId));

        var usuarios = await client.GetFromJsonAsync<List<UsuarioRolResponse>>(
            $"/api/organizaciones/{organizacionId}/roles/{rolId}/usuarios");

        Assert.Equal(2, usuarios!.Count);
    }

    [PostgresFact]
    public async Task Delete_RetiraElRol()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var usuarioId = await CrearUsuarioAsync(client, organizacionId);
        var rolId = await CrearRolAsync(client, organizacionId);
        await client.PostAsJsonAsync(RutaRolesDeUsuario(organizacionId, usuarioId), new AsignarRolRequest(rolId));

        var response = await client.DeleteAsync($"{RutaRolesDeUsuario(organizacionId, usuarioId)}/{rolId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        var restantes = await client.GetFromJsonAsync<List<UsuarioRolResponse>>($"{RutaRolesDeUsuario(organizacionId, usuarioId)}?incluirInactivos=true");
        Assert.Empty(restantes!);
    }

    [PostgresFact]
    public async Task Delete_AsignacionDeOtraOrganizacion_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var usuarioA = await CrearUsuarioAsync(client, organizacionA);
        var rolA = await CrearRolAsync(client, organizacionA);
        await client.PostAsJsonAsync(
            RutaRolesDeUsuario(organizacionA, usuarioA), new AsignarRolRequest(rolA));

        var response = await client.DeleteAsync(
            $"{RutaRolesDeUsuario(organizacionB, usuarioA)}/{rolA}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Delete_AsignacionInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var usuarioId = await CrearUsuarioAsync(client, organizacionId);
        var rolId = await CrearRolAsync(client, organizacionId);

        var response = await client.DeleteAsync($"{RutaRolesDeUsuario(organizacionId, usuarioId)}/{rolId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync(RutaRolesDeUsuario(1, 1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenInvalido_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

        var response = await client.GetAsync(RutaRolesDeUsuario(1, 1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenExpirado_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenExpirado(_fixture.UsuarioActivoId));

        var response = await client.GetAsync(RutaRolesDeUsuario(1, 1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task ForeignKeyCompuesta_ImpideAsignarUsuarioYRolDeOrganizacionesDistintas()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var usuarioA = await CrearUsuarioAsync(client, organizacionA);
        var rolB = await CrearRolAsync(client, organizacionB);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.UsuarioRoles.Add(UsuarioRol.Crear(organizacionA, usuarioA, rolB, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task ForeignKeyCompuesta_ImpideForzarLaOrganizacionDelRol()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var usuarioA = await CrearUsuarioAsync(client, organizacionA);
        var rolB = await CrearRolAsync(client, organizacionB);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.UsuarioRoles.Add(UsuarioRol.Crear(organizacionB, usuarioA, rolB, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
