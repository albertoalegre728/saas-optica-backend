using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Infrastructure.Persistence;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class TrabajadorTiendaEndpointsTests
{
    private static long _contadorRuc = 11000000000;
    private static long _contadorDni = 60000000;

    private readonly PostgresApiFixture _fixture;

    public TrabajadorTiendaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoDni() => (Interlocked.Increment(ref _contadorDni) % 100000000).ToString("D8");

    private sealed record OrganizacionRequest(string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record CrearTrabajadorRequest(
        string? TipoDocumento, string NumeroDocumento, string Nombres, string ApellidoPaterno, string ApellidoMaterno,
        DateOnly? FechaNacimiento, string? Direccion, string? Telefono, string? Celular, string? Email,
        string Cargo, string? Sexo, DateOnly? FechaIngreso);

    private sealed record IdResponse(int Id);

    private sealed record CrearTiendaRequest(string Nombre, string Direccion, string? Telefono, string? Celular);

    private sealed record AsignarRequest(int TiendaId, DateOnly? FechaInicio);

    private sealed record TrabajadorTiendaResponse(
        int Id, int TrabajadorId, int TiendaId, DateOnly FechaInicio, DateOnly? FechaFin, bool Activo, DateTimeOffset FechaCreacion);

    private sealed record FinalizarRequest(DateOnly? FechaFin);

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private Task<HttpClient> CrearClienteHttpOrganizacionAsync(int organizacionId)
    {
        var token = _fixture.CrearTokenOrganizacion(organizacionId);
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Task.FromResult(client);
    }

    private static async Task<int> CrearOrganizacionAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/platform/organizaciones",
            new OrganizacionRequest(NuevoRuc(), "Óptica Central S.A.C.", "Av. Siempre Viva 123", null, null));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrganizacionIdResponse>())!.Id;
    }

    private static async Task<int> CrearTrabajadorAsync(HttpClient client, int organizacionId, bool activo = true)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/trabajadores",
            new CrearTrabajadorRequest("DNI", NuevoDni(), "Juan", "Pérez", "Gómez", null, null, null, null, null,
                "Vendedor", null, new DateOnly(2024, 1, 15)));
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        if (!activo)
        {
            await client.PatchAsync($"/api/organizaciones/{organizacionId}/trabajadores/{id}/desactivar",
                JsonContent.Create(new { fechaCese = (DateOnly?)new DateOnly(2026, 1, 1) }));
        }

        return id;
    }

    private static async Task<int> CrearTiendaAsync(HttpClient client, int organizacionId, bool activo = true)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/tiendas",
            new CrearTiendaRequest($"Tienda {NuevoDni()}", "Dirección", null, null));
        response.EnsureSuccessStatusCode();
        var id = (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;

        if (!activo)
        {
            await client.PatchAsync($"/api/organizaciones/{organizacionId}/tiendas/{id}/desactivar", null);
        }

        return id;
    }

    private static string RutaTiendasDeTrabajador(int organizacionId, int trabajadorId)
        => $"/api/organizaciones/{organizacionId}/trabajadores/{trabajadorId}/tiendas";

    [PostgresFact]
    public async Task Post_AsignaTrabajadorATiendaYPersiste()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        var tiendaId = await CrearTiendaAsync(client, organizacionId);

        var response = await client.PostAsJsonAsync(
            RutaTiendasDeTrabajador(organizacionId, trabajadorId),
            new AsignarRequest(tiendaId, new DateOnly(2026, 1, 15)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creada = await response.Content.ReadFromJsonAsync<TrabajadorTiendaResponse>();
        Assert.NotNull(creada);
        Assert.Equal(trabajadorId, creada!.TrabajadorId);
        Assert.Equal(tiendaId, creada.TiendaId);
        Assert.True(creada.Activo);
        Assert.Null(creada.FechaFin);
    }

    [PostgresFact]
    public async Task Post_AsignacionActivaDuplicada_Devuelve409()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        var tiendaId = await CrearTiendaAsync(client, organizacionId);
        await client.PostAsJsonAsync(RutaTiendasDeTrabajador(organizacionId, trabajadorId), new AsignarRequest(tiendaId, null));

        var response = await client.PostAsJsonAsync(
            RutaTiendasDeTrabajador(organizacionId, trabajadorId), new AsignarRequest(tiendaId, null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConTrabajadorInactivo_Devuelve400()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId, activo: false);
        var tiendaId = await CrearTiendaAsync(client, organizacionId);

        var response = await client.PostAsJsonAsync(
            RutaTiendasDeTrabajador(organizacionId, trabajadorId), new AsignarRequest(tiendaId, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConTiendaInactiva_Devuelve400()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        var tiendaId = await CrearTiendaAsync(client, organizacionId, activo: false);

        var response = await client.PostAsJsonAsync(
            RutaTiendasDeTrabajador(organizacionId, trabajadorId), new AsignarRequest(tiendaId, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConTiendaDeOtraOrganizacion_Devuelve404()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var clientB = await CrearClienteHttpOrganizacionAsync(organizacionB);
        var trabajadorId = await CrearTrabajadorAsync(clientA, organizacionA);
        var tiendaB = await CrearTiendaAsync(clientB, organizacionB);

        var response = await clientA.PostAsJsonAsync(
            RutaTiendasDeTrabajador(organizacionA, trabajadorId), new AsignarRequest(tiendaB, null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaTiendasDeTrabajadorFiltrandoVigentes()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        var tiendaA = await CrearTiendaAsync(client, organizacionId);
        var tiendaB = await CrearTiendaAsync(client, organizacionId);
        var vigente = await AsignarAsync(client, organizacionId, trabajadorId, tiendaA);
        var historica = await AsignarAsync(client, organizacionId, trabajadorId, tiendaB);
        await client.PatchAsync($"/api/organizaciones/{organizacionId}/trabajador-tiendas/{historica.Id}/finalizar",
            JsonContent.Create(new FinalizarRequest(new DateOnly(2026, 6, 30))));

        var vigentes = await client.GetFromJsonAsync<List<TrabajadorTiendaResponse>>(
            RutaTiendasDeTrabajador(organizacionId, trabajadorId));
        var todos = await client.GetFromJsonAsync<List<TrabajadorTiendaResponse>>(
            $"{RutaTiendasDeTrabajador(organizacionId, trabajadorId)}?incluirHistoricos=true");

        Assert.Single(vigentes!);
        Assert.Equal(vigente.Id, vigentes![0].Id);
        Assert.Equal(2, todos!.Count);
    }

    [PostgresFact]
    public async Task Get_ListaTrabajadoresDeTienda()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorA = await CrearTrabajadorAsync(client, organizacionId);
        var trabajadorB = await CrearTrabajadorAsync(client, organizacionId);
        var tiendaId = await CrearTiendaAsync(client, organizacionId);
        await AsignarAsync(client, organizacionId, trabajadorA, tiendaId);
        await AsignarAsync(client, organizacionId, trabajadorB, tiendaId);

        var trabajadores = await client.GetFromJsonAsync<List<TrabajadorTiendaResponse>>(
            $"/api/organizaciones/{organizacionId}/tiendas/{tiendaId}/trabajadores");

        Assert.Equal(2, trabajadores!.Count);
    }

    [PostgresFact]
    public async Task Patch_FinalizaYReactiva()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        var tiendaId = await CrearTiendaAsync(client, organizacionId);
        var asignacion = await AsignarAsync(client, organizacionId, trabajadorId, tiendaId);

        var finalizar = await client.PatchAsync(
            $"/api/organizaciones/{organizacionId}/trabajador-tiendas/{asignacion.Id}/finalizar",
            JsonContent.Create(new FinalizarRequest(new DateOnly(2026, 6, 30))));
        Assert.Equal(HttpStatusCode.NoContent, finalizar.StatusCode);

        var historial = await client.GetFromJsonAsync<List<TrabajadorTiendaResponse>>(
            $"{RutaTiendasDeTrabajador(organizacionId, trabajadorId)}?incluirHistoricos=true");
        Assert.False(historial![0].Activo);
        Assert.Equal(new DateOnly(2026, 6, 30), historial[0].FechaFin);

        var reactivar = await client.PatchAsync(
            $"/api/organizaciones/{organizacionId}/trabajador-tiendas/{asignacion.Id}/reactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, reactivar.StatusCode);

        var vigentes = await client.GetFromJsonAsync<List<TrabajadorTiendaResponse>>(
            RutaTiendasDeTrabajador(organizacionId, trabajadorId));
        Assert.True(vigentes![0].Activo);
        Assert.Null(vigentes[0].FechaFin);
    }

    [PostgresFact]
    public async Task SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync("/api/organizaciones/1/trabajadores/1/tiendas");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenInvalido_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

        var response = await client.GetAsync("/api/organizaciones/1/trabajadores/1/tiendas");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenExpirado_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenExpirado(_fixture.UsuarioActivoId));

        var response = await client.GetAsync("/api/organizaciones/1/trabajadores/1/tiendas");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task ForeignKeyCompuesta_ImpideAsignarTrabajadorYTiendaDeOrganizacionesDistintas()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var clientB = await CrearClienteHttpOrganizacionAsync(organizacionB);
        var trabajadorA = await CrearTrabajadorAsync(clientA, organizacionA);
        var tiendaB = await CrearTiendaAsync(clientB, organizacionB);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TrabajadorTiendas.Add(TrabajadorTienda.Crear(organizacionA, trabajadorA, tiendaB, new DateOnly(2026, 1, 1), DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task IndiceUnicoParcial_ImpideDosActivasDeLaMismaPareja()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        var tiendaId = await CrearTiendaAsync(client, organizacionId);
        await AsignarAsync(client, organizacionId, trabajadorId, tiendaId);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TrabajadorTiendas.Add(TrabajadorTienda.Crear(organizacionId, trabajadorId, tiendaId, new DateOnly(2026, 2, 1), DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    private static async Task<TrabajadorTiendaResponse> AsignarAsync(
        HttpClient client, int organizacionId, int trabajadorId, int tiendaId)
    {
        var response = await client.PostAsJsonAsync(
            RutaTiendasDeTrabajador(organizacionId, trabajadorId),
            new AsignarRequest(tiendaId, new DateOnly(2026, 1, 1)));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TrabajadorTiendaResponse>())!;
    }
}
