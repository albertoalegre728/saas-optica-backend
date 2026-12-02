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
public class UbicacionInventarioEndpointsTests
{
    private static long _contadorRuc = 84000000000;
    private static long _contador = 60000000;

    private readonly PostgresApiFixture _fixture;

    public UbicacionInventarioEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoTexto(string prefijo) =>
        $"{prefijo}-{Interlocked.Increment(ref _contador)}";

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record CrearUsuarioRequest(string Username, string Email, string Password, string Nombre);

    private sealed record UsuarioIdResponse(int Id);

    private sealed record CrearTiendaRequest(string Nombre, string Direccion, string? Telefono, string? Celular);

    private sealed record TiendaIdResponse(int Id);

    private sealed record AsignarTiendaRequest(int TiendaId);

    private sealed record UbicacionRequest(string Nombre);

    private sealed record UbicacionResponse(
        int Id, string Nombre, int TiendaId, bool Activo, DateTimeOffset FechaCreacion);

    private async Task<HttpClient> CrearClientePlataformaAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private HttpClient CrearClienteOrganizacion(int organizacionId, int usuarioId)
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenOrganizacion(organizacionId, usuarioId));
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

    private static async Task<int> CrearUsuarioAsync(HttpClient plataforma, int organizacionId)
    {
        var username = NuevoTexto("ubic-user");
        var response = await plataforma.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/usuarios",
            new CrearUsuarioRequest(username, $"{username}@optica.test", "Secret123!", "Usuario"));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<UsuarioIdResponse>())!.Id;
    }

    private static async Task<int> CrearTiendaAsync(HttpClient organizacion, int organizacionId)
    {
        var response = await organizacion.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/tiendas",
            new CrearTiendaRequest(NuevoTexto("Tienda"), "Dirección", null, null));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<TiendaIdResponse>())!.Id;
    }

    private static async Task AsignarTiendaAsync(
        HttpClient organizacion, int usuarioId, int tiendaId)
    {
        var response = await organizacion.PostAsJsonAsync(
            $"/api/usuarios/{usuarioId}/tiendas",
            new AsignarTiendaRequest(tiendaId));
        response.EnsureSuccessStatusCode();
    }

    private static string Ruta(int tiendaId) =>
        $"/api/tiendas/{tiendaId}/ubicaciones-inventario";

    [PostgresFact]
    public async Task Post_CreaUbicacionNormalizadaYActiva()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(organizacion, organizacionId);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaId);

        var response = await organizacion.PostAsJsonAsync(
            Ruta(tiendaId), new UbicacionRequest("  Vitrina Principal  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creada = await response.Content.ReadFromJsonAsync<UbicacionResponse>();
        Assert.NotNull(creada);
        Assert.Equal("VITRINA PRINCIPAL", creada!.Nombre);
        Assert.Equal(tiendaId, creada.TiendaId);
        Assert.True(creada.Activo);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entidad = await db.UbicacionesInventario.SingleAsync(u => u.Id == creada.Id);
        Assert.Equal("VITRINA PRINCIPAL", entidad.Nombre);
        Assert.Equal(tiendaId, entidad.TiendaId);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(organizacion, organizacionId);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaId);
        var activa = await CrearUbicacionAsync(organizacion, tiendaId, "ESTANTE 01");
        var inactiva = await CrearUbicacionAsync(organizacion, tiendaId, "ESTANTE 02");
        await organizacion.PatchAsync($"{Ruta(tiendaId)}/{inactiva.Id}/desactivar", null);

        var activas = await organizacion.GetFromJsonAsync<List<UbicacionResponse>>(
            $"{Ruta(tiendaId)}?activo=true");
        var inactivas = await organizacion.GetFromJsonAsync<List<UbicacionResponse>>(
            $"{Ruta(tiendaId)}?activo=false");
        var todas = await organizacion.GetFromJsonAsync<List<UbicacionResponse>>(Ruta(tiendaId));

        Assert.Contains(activas!, u => u.Id == activa.Id);
        Assert.DoesNotContain(activas!, u => u.Id == inactiva.Id);
        Assert.Contains(inactivas!, u => u.Id == inactiva.Id);
        Assert.Equal(2, todas!.Count);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(organizacion, organizacionId);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaId);

        var response = await organizacion.GetAsync($"{Ruta(tiendaId)}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EditaNombreConservandoTiendaEstadoYFecha()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(organizacion, organizacionId);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaId);
        var creada = await CrearUbicacionAsync(organizacion, tiendaId, "ESTANTE 01");
        var inicial = await organizacion.GetFromJsonAsync<UbicacionResponse>(
            $"{Ruta(tiendaId)}/{creada.Id}");
        await organizacion.PatchAsync($"{Ruta(tiendaId)}/{creada.Id}/desactivar", null);

        var response = await organizacion.PutAsJsonAsync(
            $"{Ruta(tiendaId)}/{creada.Id}", new UbicacionRequest("  modulo de lunas  "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editada = await response.Content.ReadFromJsonAsync<UbicacionResponse>();
        Assert.Equal("MODULO DE LUNAS", editada!.Nombre);
        Assert.Equal(tiendaId, editada.TiendaId);
        Assert.False(editada.Activo);
        Assert.Equal(inicial!.FechaCreacion, editada.FechaCreacion);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaSinEliminar()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(organizacion, organizacionId);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaId);
        var creada = await CrearUbicacionAsync(organizacion, tiendaId, "ALMACEN");

        Assert.Equal(HttpStatusCode.NoContent,
            (await organizacion.PatchAsync($"{Ruta(tiendaId)}/{creada.Id}/desactivar", null)).StatusCode);
        Assert.False((await organizacion.GetFromJsonAsync<UbicacionResponse>(
            $"{Ruta(tiendaId)}/{creada.Id}"))!.Activo);

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.UbicacionesInventario.AnyAsync(u => u.Id == creada.Id));
        }

        Assert.Equal(HttpStatusCode.NoContent,
            (await organizacion.PatchAsync($"{Ruta(tiendaId)}/{creada.Id}/reactivar", null)).StatusCode);
        Assert.True((await organizacion.GetFromJsonAsync<UbicacionResponse>(
            $"{Ruta(tiendaId)}/{creada.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoEnLaTienda_Devuelve409()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(organizacion, organizacionId);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaId);
        await CrearUbicacionAsync(organizacion, tiendaId, "VITRINA PRINCIPAL");

        var response = await organizacion.PostAsJsonAsync(
            Ruta(tiendaId), new UbicacionRequest("  vitrina principal  "));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_MismoNombreEnOtraTienda_EsPermitido()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaA = await CrearTiendaAsync(organizacion, organizacionId);
        var tiendaB = await CrearTiendaAsync(organizacion, organizacionId);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaA);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaB);
        await CrearUbicacionAsync(organizacion, tiendaA, "VITRINA PRINCIPAL");

        var response = await organizacion.PostAsJsonAsync(
            Ruta(tiendaB), new UbicacionRequest("VITRINA PRINCIPAL"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_TiendaNoAsignada_Devuelve403()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(organizacion, organizacionId);

        var response = await organizacion.PostAsJsonAsync(
            Ruta(tiendaId), new UbicacionRequest("VITRINA PRINCIPAL"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_TiendaDeOtraOrganizacion_Devuelve404()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var usuarioA = await CrearUsuarioAsync(plataforma, organizacionA);
        var clientA = CrearClienteOrganizacion(organizacionA, usuarioA);
        var clientB = CrearClienteOrganizacion(
            organizacionB, await CrearUsuarioAsync(plataforma, organizacionB));
        var tiendaB = await CrearTiendaAsync(clientB, organizacionB);

        var response = await clientA.PostAsJsonAsync(
            Ruta(tiendaB), new UbicacionRequest("VITRINA PRINCIPAL"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_TokenDePlataforma_Devuelve403()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(organizacion, organizacionId);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaId);

        var response = await plataforma.PostAsJsonAsync(
            Ruta(tiendaId), new UbicacionRequest("VITRINA PRINCIPAL"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.PostAsJsonAsync(
            Ruta(1), new UbicacionRequest("VITRINA PRINCIPAL"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task UnicidadCompuesta_EstaEnPostgres()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var organizacion = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(organizacion, organizacionId);
        await AsignarTiendaAsync(organizacion, usuarioId, tiendaId);
        await CrearUbicacionAsync(organizacion, tiendaId, "VITRINA PRINCIPAL");

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.UbicacionesInventario.Add(UbicacionInventario.Crear(
            tiendaId, "VITRINA PRINCIPAL", DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    private static async Task<UbicacionResponse> CrearUbicacionAsync(
        HttpClient client, int tiendaId, string nombre)
    {
        var response = await client.PostAsJsonAsync(Ruta(tiendaId), new UbicacionRequest(nombre));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<UbicacionResponse>())!;
    }
}
