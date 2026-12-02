using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Infrastructure.Persistence;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class SesionCajaEndpointsTests
{
    private static long _contadorRuc = 86000000000;
    private static long _contadorDni = 72000000;
    private static long _contador = 81000000;

    private readonly PostgresApiFixture _fixture;

    public SesionCajaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoDni() => Interlocked.Increment(ref _contadorDni).ToString("D8");

    private static string NuevoTexto(string prefijo) =>
        $"{prefijo}-{Interlocked.Increment(ref _contador)}";

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record IdResponse(int Id);

    private sealed record CrearUsuarioRequest(string Username, string Email, string Password, string Nombre);

    private sealed record CrearTiendaRequest(string Nombre, string Direccion, string? Telefono, string? Celular);

    private sealed record AsignarTiendaRequest(int TiendaId);

    private sealed record CrearTrabajadorRequest(
        string TipoDocumento, string NumeroDocumento, string Nombres, string ApellidoPaterno,
        string ApellidoMaterno, DateOnly? FechaNacimiento, string? Direccion, string? Telefono,
        string? Celular, string? Email, string Cargo, string? Sexo, DateOnly? FechaIngreso);

    private sealed record AbrirSesionRequest(
        int TiendaId, int TrabajadorId, decimal EfectivoApertura, string? Observacion);

    private sealed record SesionResponse(
        int Id, int TiendaId, DateTimeOffset FechaApertura, DateTimeOffset? FechaCierre,
        decimal EfectivoApertura, decimal? EfectivoContado, int TrabajadorId,
        int UsuarioAperturaId, int? UsuarioCierreId, string? Observacion,
        List<object> Detalles);

    private sealed record Escenario(
        int OrganizacionId, int UsuarioId, int TrabajadorId, int TiendaId,
        HttpClient Client, HttpClient Plataforma);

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

    private static async Task<int> LeerIdAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private static async Task<int> CrearOrganizacionAsync(HttpClient plataforma)
    {
        var response = await plataforma.PostAsJsonAsync(
            "/api/platform/organizaciones",
            new OrganizacionRequest(NuevoRuc(), "Óptica de Prueba S.A.C.", "Av. Prueba 123", null, null));
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearUsuarioAsync(HttpClient plataforma, int organizacionId)
    {
        var username = NuevoTexto("caja-user");
        var response = await plataforma.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/usuarios",
            new CrearUsuarioRequest(username, $"{username}@optica.test", "Secret123!", "Usuario"));
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearTiendaAsync(HttpClient client, int organizacionId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/tiendas",
            new CrearTiendaRequest(NuevoTexto("Tienda"), "Dirección", null, null));
        return await LeerIdAsync(response);
    }

    private static async Task AsignarTiendaAsync(HttpClient client, int usuarioId, int tiendaId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/usuarios/{usuarioId}/tiendas", new AsignarTiendaRequest(tiendaId));
        response.EnsureSuccessStatusCode();
    }

    private static async Task<int> CrearTrabajadorAsync(HttpClient client, int organizacionId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/trabajadores",
            new CrearTrabajadorRequest(
                "DNI", NuevoDni(), "Juan", "Pérez", "Gómez", null, null, null, null, null,
                "Cajero", null, new DateOnly(2024, 1, 15)));
        return await LeerIdAsync(response);
    }

    private async Task<Escenario> PrepararEscenarioAsync()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var client = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(client, organizacionId);
        await AsignarTiendaAsync(client, usuarioId, tiendaId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);

        return new Escenario(
            organizacionId, usuarioId, trabajadorId, tiendaId, client, plataforma);
    }

    private static async Task<SesionResponse> AbrirAsync(
        HttpClient client, Escenario e, decimal efectivo = 100m, string? observacion = "Turno mañana")
    {
        var response = await client.PostAsJsonAsync(
            "/api/sesiones-caja",
            new AbrirSesionRequest(e.TiendaId, e.TrabajadorId, efectivo, observacion));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<SesionResponse>())!;
    }

    [PostgresFact]
    public async Task Post_AbreSesionYPersiste()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.PostAsJsonAsync(
            "/api/sesiones-caja",
            new AbrirSesionRequest(e.TiendaId, e.TrabajadorId, 100m, "  Turno mañana  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var sesion = await response.Content.ReadFromJsonAsync<SesionResponse>();
        Assert.NotNull(sesion);
        Assert.Equal(e.TiendaId, sesion!.TiendaId);
        Assert.Equal(e.TrabajadorId, sesion.TrabajadorId);
        Assert.Equal(e.UsuarioId, sesion.UsuarioAperturaId);
        Assert.Equal(100m, sesion.EfectivoApertura);
        Assert.Equal("Turno mañana", sesion.Observacion);
        Assert.Null(sesion.FechaCierre);
        Assert.Null(sesion.EfectivoContado);
        Assert.Null(sesion.UsuarioCierreId);
        Assert.Empty(sesion.Detalles);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entidad = await db.SesionCajas.SingleAsync(s => s.Id == sesion.Id);
        Assert.Null(entidad.FechaCierre);
    }

    [PostgresFact]
    public async Task Post_SegundaSesionAbierta_Devuelve409()
    {
        var e = await PrepararEscenarioAsync();
        await AbrirAsync(e.Client, e);

        var response = await e.Client.PostAsJsonAsync(
            "/api/sesiones-caja",
            new AbrirSesionRequest(e.TiendaId, e.TrabajadorId, 50m, null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_AperturasConcurrentes_SoloUnaTieneExito()
    {
        var e = await PrepararEscenarioAsync();
        var token = _fixture.CrearTokenOrganizacion(e.OrganizacionId, e.UsuarioId);
        var clientA = _fixture.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var clientB = _fixture.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var solicitud = new AbrirSesionRequest(e.TiendaId, e.TrabajadorId, 100m, null);

        var respuestas = await Task.WhenAll(
            clientA.PostAsJsonAsync("/api/sesiones-caja", solicitud),
            clientB.PostAsJsonAsync("/api/sesiones-caja", solicitud));

        Assert.Contains(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Contains(respuestas, r => r.StatusCode == HttpStatusCode.Conflict);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.SesionCajas.CountAsync(
            s => s.TiendaId == e.TiendaId && s.FechaCierre == null));
    }

    [PostgresFact]
    public async Task Post_TiendaNoAsignada_Devuelve403()
    {
        var e = await PrepararEscenarioAsync();
        var otraTienda = await CrearTiendaAsync(e.Client, e.OrganizacionId);

        var response = await e.Client.PostAsJsonAsync(
            "/api/sesiones-caja",
            new AbrirSesionRequest(otraTienda, e.TrabajadorId, 100m, null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_TrabajadorInactivo_Devuelve400()
    {
        var e = await PrepararEscenarioAsync();
        var desactivar = await e.Client.PatchAsync(
            $"/api/organizaciones/{e.OrganizacionId}/trabajadores/{e.TrabajadorId}/desactivar",
            JsonContent.Create(new { fechaCese = "2026-01-01" }));
        desactivar.EnsureSuccessStatusCode();

        var response = await e.Client.PostAsJsonAsync(
            "/api/sesiones-caja",
            new AbrirSesionRequest(e.TiendaId, e.TrabajadorId, 100m, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_EfectivoNegativo_Devuelve400()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.PostAsJsonAsync(
            "/api/sesiones-caja",
            new AbrirSesionRequest(e.TiendaId, e.TrabajadorId, -1m, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorTiendaYEstado()
    {
        var e = await PrepararEscenarioAsync();
        var sesion = await AbrirAsync(e.Client, e);

        var todas = await e.Client.GetFromJsonAsync<List<SesionResponse>>("/api/sesiones-caja");
        var porTienda = await e.Client.GetFromJsonAsync<List<SesionResponse>>(
            $"/api/sesiones-caja?tiendaId={e.TiendaId}");
        var abiertas = await e.Client.GetFromJsonAsync<List<SesionResponse>>(
            "/api/sesiones-caja?abierta=true");
        var cerradas = await e.Client.GetFromJsonAsync<List<SesionResponse>>(
            "/api/sesiones-caja?abierta=false");

        Assert.Contains(todas!, s => s.Id == sesion.Id);
        Assert.Contains(porTienda!, s => s.Id == sesion.Id);
        Assert.Contains(abiertas!, s => s.Id == sesion.Id);
        Assert.DoesNotContain(cerradas!, s => s.Id == sesion.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.GetAsync("/api/sesiones-caja/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task OtraTiendaNoAutorizada_NoEsVisible()
    {
        var e = await PrepararEscenarioAsync();
        var plataforma = e.Plataforma;
        var usuarioB = await CrearUsuarioAsync(plataforma, e.OrganizacionId);
        var clientB = CrearClienteOrganizacion(e.OrganizacionId, usuarioB);
        var tiendaB = await CrearTiendaAsync(clientB, e.OrganizacionId);
        await AsignarTiendaAsync(clientB, usuarioB, tiendaB);
        var trabajadorB = await CrearTrabajadorAsync(clientB, e.OrganizacionId);
        var sesionB = await AbrirAsync(clientB, new Escenario(
            e.OrganizacionId, usuarioB, trabajadorB, tiendaB, clientB, plataforma));

        var listadoA = await e.Client.GetFromJsonAsync<List<SesionResponse>>("/api/sesiones-caja");
        Assert.DoesNotContain(listadoA!, s => s.Id == sesionB.Id);

        var porId = await e.Client.GetAsync($"/api/sesiones-caja/{sesionB.Id}");
        Assert.Equal(HttpStatusCode.NotFound, porId.StatusCode);
    }

    [PostgresFact]
    public async Task Post_TokenDePlataforma_Devuelve403()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Plataforma.PostAsJsonAsync(
            "/api/sesiones-caja",
            new AbrirSesionRequest(e.TiendaId, e.TrabajadorId, 100m, null));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_SinToken_Devuelve401()
    {
        var e = await PrepararEscenarioAsync();
        var client = _fixture.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/sesiones-caja",
            new AbrirSesionRequest(e.TiendaId, e.TrabajadorId, 100m, null));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
