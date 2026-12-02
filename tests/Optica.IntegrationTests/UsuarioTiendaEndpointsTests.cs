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
public class UsuarioTiendaEndpointsTests
{
    private static long _contadorRuc = 82000000000;
    private static long _contadorUsuario = 32000000;
    private static long _contadorTienda = 42000000;

    private readonly PostgresApiFixture _fixture;

    public UsuarioTiendaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoUsuario() => $"ut-user-{Interlocked.Increment(ref _contadorUsuario)}";

    private static string NuevaTienda() => $"Tienda {Interlocked.Increment(ref _contadorTienda)}";

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record CrearUsuarioRequest(string Username, string Email, string Password, string Nombre);

    private sealed record UsuarioIdResponse(int Id);

    private sealed record CrearTiendaRequest(string Nombre, string Direccion, string? Telefono, string? Celular);

    private sealed record TiendaIdResponse(int Id);

    private sealed record AsignarTiendaRequest(int TiendaId);

    private sealed record UsuarioTiendaResponse(
        int Id, int UsuarioId, int TiendaId, DateTimeOffset FechaCreacion);

    private async Task<HttpClient> CrearClientePlataformaAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private HttpClient CrearClienteOrganizacion(int organizacionId)
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenOrganizacion(organizacionId));
        return client;
    }

    private static async Task<int> CrearOrganizacionAsync(HttpClient plataforma)
    {
        var response = await plataforma.PostAsJsonAsync(
            "/api/platform/organizaciones",
            new OrganizacionRequest(NuevoRuc(), "Óptica de Prueba S.A.C.", "Av. Prueba 123", null, null));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<OrganizacionIdResponse>())!.Id;
    }

    private static async Task<int> CrearUsuarioAsync(
        HttpClient plataforma, int organizacionId, bool activo = true)
    {
        var username = NuevoUsuario();
        var response = await plataforma.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/usuarios",
            new CrearUsuarioRequest(username, $"{username}@optica.test", "Secret123!", "Usuario"));
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<UsuarioIdResponse>())!.Id;

        if (!activo)
        {
            await plataforma.PatchAsync(
                $"/api/organizaciones/{organizacionId}/usuarios/{id}/desactivar", null);
        }

        return id;
    }

    private async Task<int> CrearTiendaAsync(
        int organizacionId, bool activo = true, string? nombre = null)
    {
        var client = CrearClienteOrganizacion(organizacionId);
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/tiendas",
            new CrearTiendaRequest(nombre ?? NuevaTienda(), "Dirección", null, null));
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<TiendaIdResponse>())!.Id;

        if (!activo)
        {
            await client.PatchAsync(
                $"/api/organizaciones/{organizacionId}/tiendas/{id}/desactivar", null);
        }

        return id;
    }

    private static string Ruta(int usuarioId) => $"/api/usuarios/{usuarioId}/tiendas";

    [PostgresFact]
    public async Task Post_AsignaTiendaYPersiste()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var tiendaId = await CrearTiendaAsync(organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(usuarioId), new AsignarTiendaRequest(tiendaId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creada = await response.Content.ReadFromJsonAsync<UsuarioTiendaResponse>();
        Assert.NotNull(creada);
        Assert.Equal(usuarioId, creada!.UsuarioId);
        Assert.Equal(tiendaId, creada.TiendaId);

        var listado = await client.GetFromJsonAsync<List<UsuarioTiendaResponse>>(Ruta(usuarioId));
        Assert.Contains(listado!, a => a.Id == creada.Id);
    }

    [PostgresFact]
    public async Task Post_AsignacionDuplicada_Devuelve409()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var tiendaId = await CrearTiendaAsync(organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);
        await client.PostAsJsonAsync(Ruta(usuarioId), new AsignarTiendaRequest(tiendaId));

        var response = await client.PostAsJsonAsync(Ruta(usuarioId), new AsignarTiendaRequest(tiendaId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConUsuarioInexistente_Devuelve404()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var tiendaId = await CrearTiendaAsync(organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(99999999), new AsignarTiendaRequest(tiendaId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConTiendaInexistente_Devuelve404()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(usuarioId), new AsignarTiendaRequest(99999999));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConTiendaDeOtraOrganizacion_Devuelve404()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var usuarioA = await CrearUsuarioAsync(plataforma, organizacionA);
        var tiendaB = await CrearTiendaAsync(organizacionB);
        var client = CrearClienteOrganizacion(organizacionA);

        var response = await client.PostAsJsonAsync(Ruta(usuarioA), new AsignarTiendaRequest(tiendaB));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConUsuarioInactivo_Devuelve400()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId, activo: false);
        var tiendaId = await CrearTiendaAsync(organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(usuarioId), new AsignarTiendaRequest(tiendaId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConTiendaInactiva_Devuelve400()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var tiendaId = await CrearTiendaAsync(organizacionId, activo: false);
        var client = CrearClienteOrganizacion(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(usuarioId), new AsignarTiendaRequest(tiendaId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaSoloLasTiendasDelUsuario()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioA = await CrearUsuarioAsync(plataforma, organizacionId);
        var usuarioB = await CrearUsuarioAsync(plataforma, organizacionId);
        var tiendaA = await CrearTiendaAsync(organizacionId);
        var tiendaB = await CrearTiendaAsync(organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);
        await client.PostAsJsonAsync(Ruta(usuarioA), new AsignarTiendaRequest(tiendaA));
        await client.PostAsJsonAsync(Ruta(usuarioB), new AsignarTiendaRequest(tiendaB));

        var listado = await client.GetFromJsonAsync<List<UsuarioTiendaResponse>>(Ruta(usuarioA));

        Assert.Single(listado!);
        Assert.Equal(tiendaA, listado![0].TiendaId);
    }

    [PostgresFact]
    public async Task Get_UsuarioSinTiendas_DevuelveListaVacia()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);

        var listado = await client.GetFromJsonAsync<List<UsuarioTiendaResponse>>(Ruta(usuarioId));

        Assert.Empty(listado!);
    }

    [PostgresFact]
    public async Task Delete_RetiraSoloLaAsignacion()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var tiendaId = await CrearTiendaAsync(organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);
        await client.PostAsJsonAsync(Ruta(usuarioId), new AsignarTiendaRequest(tiendaId));

        var response = await client.DeleteAsync($"{Ruta(usuarioId)}/{tiendaId}");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty((await client.GetFromJsonAsync<List<UsuarioTiendaResponse>>(Ruta(usuarioId)))!);

        var usuario = await plataforma.GetAsync($"/api/organizaciones/{organizacionId}/usuarios/{usuarioId}");
        Assert.Equal(HttpStatusCode.OK, usuario.StatusCode);

        var tienda = await client.GetAsync($"/api/organizaciones/{organizacionId}/tiendas/{tiendaId}");
        Assert.Equal(HttpStatusCode.OK, tienda.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.TrabajadorTiendas.AnyAsync(t => t.OrganizacionId == organizacionId));
    }

    [PostgresFact]
    public async Task Delete_AsignacionInexistente_Devuelve404()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var tiendaId = await CrearTiendaAsync(organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);

        var response = await client.DeleteAsync($"{Ruta(usuarioId)}/{tiendaId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Delete_AsignacionDeOtraOrganizacion_Devuelve404()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var usuarioA = await CrearUsuarioAsync(plataforma, organizacionA);
        var tiendaA = await CrearTiendaAsync(organizacionA);
        await CrearClienteOrganizacion(organizacionA)
            .PostAsJsonAsync(Ruta(usuarioA), new AsignarTiendaRequest(tiendaA));

        var response = await CrearClienteOrganizacion(organizacionB)
            .DeleteAsync($"{Ruta(usuarioA)}/{tiendaA}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_NoExponePasswordHash()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var tiendaId = await CrearTiendaAsync(organizacionId);
        var client = CrearClienteOrganizacion(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(usuarioId), new AsignarTiendaRequest(tiendaId));

        var crudo = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", crudo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("hash", crudo, StringComparison.OrdinalIgnoreCase);
    }

    [PostgresFact]
    public async Task TokenDePlataforma_NoAccedeAEndpointDeUsuarioTienda()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);

        var response = await plataforma.GetAsync(Ruta(usuarioId));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task ForeignKeyCompuesta_ImpideAsignarTiendaDeOtraOrganizacion()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var usuarioA = await CrearUsuarioAsync(plataforma, organizacionA);
        var tiendaB = await CrearTiendaAsync(organizacionB);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.UsuarioTiendas.Add(UsuarioTienda.Crear(
            organizacionA, usuarioA, tiendaB, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task Unicidad_ImpideDuplicarAsignacion()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var tiendaId = await CrearTiendaAsync(organizacionId);
        await CrearClienteOrganizacion(organizacionId)
            .PostAsJsonAsync(Ruta(usuarioId), new AsignarTiendaRequest(tiendaId));

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.UsuarioTiendas.Add(UsuarioTienda.Crear(
            organizacionId, usuarioId, tiendaId, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
