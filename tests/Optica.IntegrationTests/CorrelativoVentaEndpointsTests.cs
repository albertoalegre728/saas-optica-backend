using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Application.Common;
using Optica.Application.Common.Exceptions;
using Optica.Application.CorrelativosVenta;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class CorrelativoVentaEndpointsTests
{
    private static long _contadorRuc = 87000000000;
    private static long _contador = 92000000;

    private readonly PostgresApiFixture _fixture;

    public CorrelativoVentaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoTexto(string prefijo) =>
        $"{prefijo}-{Interlocked.Increment(ref _contador)}";

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record IdResponse(int Id);

    private sealed record CrearUsuarioRequest(string Username, string Email, string Password, string Nombre);

    private sealed record CrearTiendaRequest(string Nombre, string Direccion, string? Telefono, string? Celular);

    private sealed record AsignarTiendaRequest(int TiendaId);

    private sealed record CrearCorrelativoRequest(int TiendaId, string Serie, long NumeroInicial);

    private sealed record EditarCorrelativoRequest(string Serie);

    private sealed record CorrelativoResponse(
        int Id, int TiendaId, string Serie, long UltimoNumero, bool Activo,
        DateTimeOffset FechaCreacion);

    private sealed record Escenario(
        int OrganizacionId, int UsuarioId, int TiendaId, HttpClient Client, HttpClient Plataforma);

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
        var username = NuevoTexto("corr-user");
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

    private static async Task<CorrelativoResponse> CrearCorrelativoAsync(
        HttpClient client, int tiendaId, string serie = "V001", long numeroInicial = 100)
    {
        var response = await client.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(tiendaId, serie, numeroInicial));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<CorrelativoResponse>())!;
    }

    private async Task<Escenario> PrepararEscenarioAsync()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var client = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(client, organizacionId);
        await AsignarTiendaAsync(client, usuarioId, tiendaId);

        return new Escenario(organizacionId, usuarioId, tiendaId, client, plataforma);
    }

    [PostgresFact]
    public async Task Post_CreaCorrelativoConUltimoNumeroAnteriorAlInicial()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(e.TiendaId, "  V001  ", 100));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<CorrelativoResponse>();
        Assert.NotNull(creado);
        Assert.Equal(e.TiendaId, creado!.TiendaId);
        Assert.Equal("V001", creado.Serie);
        Assert.Equal(99, creado.UltimoNumero);
        Assert.True(creado.Activo);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entidad = await db.CorrelativosVenta.SingleAsync(c => c.Id == creado.Id);
        Assert.Equal(99, entidad.UltimoNumero);
    }

    [PostgresFact]
    public async Task Post_SegundaConfiguracionParaLaTienda_Devuelve409()
    {
        var e = await PrepararEscenarioAsync();
        await CrearCorrelativoAsync(e.Client, e.TiendaId);

        var response = await e.Client.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(e.TiendaId, "V002", 1));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_TiendaNoAsignada_Devuelve403()
    {
        var e = await PrepararEscenarioAsync();
        var otraTienda = await CrearTiendaAsync(e.Client, e.OrganizacionId);

        var response = await e.Client.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(otraTienda, "V001", 1));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_TiendaDeOtraOrganizacion_Devuelve404()
    {
        var e = await PrepararEscenarioAsync();
        var plataforma = e.Plataforma;
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var usuarioB = await CrearUsuarioAsync(plataforma, organizacionB);
        var clientB = CrearClienteOrganizacion(organizacionB, usuarioB);
        var tiendaB = await CrearTiendaAsync(clientB, organizacionB);

        var response = await e.Client.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(tiendaB, "V001", 1));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_NumeroInicialInvalido_Devuelve400()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(e.TiendaId, "V001", 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_SerieVacia_Devuelve400()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(e.TiendaId, "   ", 1));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_PorTiendaYEdicionDeSerie()
    {
        var e = await PrepararEscenarioAsync();
        var creado = await CrearCorrelativoAsync(e.Client, e.TiendaId);

        var obtenido = await e.Client.GetFromJsonAsync<CorrelativoResponse>(
            $"/api/correlativos-venta/tienda/{e.TiendaId}");
        Assert.Equal(creado.Id, obtenido!.Id);

        var editado = await e.Client.PutAsJsonAsync(
            $"/api/correlativos-venta/{creado.Id}",
            new EditarCorrelativoRequest("  V002  "));
        Assert.Equal(HttpStatusCode.OK, editado.StatusCode);
        var cuerpo = await editado.Content.ReadFromJsonAsync<CorrelativoResponse>();
        Assert.Equal("V002", cuerpo!.Serie);
        Assert.Equal(creado.UltimoNumero, cuerpo.UltimoNumero);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaConservandoUltimoNumero()
    {
        var e = await PrepararEscenarioAsync();
        var creado = await CrearCorrelativoAsync(e.Client, e.TiendaId);

        Assert.Equal(HttpStatusCode.NoContent,
            (await e.Client.PatchAsync($"{Ruta(e.Client)}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.False((await e.Client.GetFromJsonAsync<CorrelativoResponse>(
            $"{Ruta(e.Client)}/tienda/{e.TiendaId}"))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent,
            (await e.Client.PatchAsync($"{Ruta(e.Client)}/{creado.Id}/reactivar", null)).StatusCode);
        var reactivado = await e.Client.GetFromJsonAsync<CorrelativoResponse>(
            $"{Ruta(e.Client)}/tienda/{e.TiendaId}");
        Assert.True(reactivado!.Activo);
        Assert.Equal(creado.UltimoNumero, reactivado.UltimoNumero);
    }

    private static string Ruta(HttpClient client) => "/api/correlativos-venta";

    [PostgresFact]
    public async Task Post_TokenDePlataforma_Devuelve403()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Plataforma.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(e.TiendaId, "V001", 1));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_SinToken_Devuelve401()
    {
        var e = await PrepararEscenarioAsync();
        var client = _fixture.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(e.TiendaId, "V001", 1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task UnicidadDeConfiguracionPorTienda_EstaEnPostgres()
    {
        var e = await PrepararEscenarioAsync();
        await CrearCorrelativoAsync(e.Client, e.TiendaId);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.CorrelativosVenta.Add(CorrelativoVenta.Crear(
            e.TiendaId, "V999", 1, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task AsignacionDeNumeros_EsSecuencialYAtomica()
    {
        var e = await PrepararEscenarioAsync();
        await CrearCorrelativoAsync(e.Client, e.TiendaId, "V001", 100);

        using var scope = _fixture.Factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<ICorrelativoVentaRepository>();

        var primero = await repositorio.ObtenerSiguienteNumeroAsync(e.TiendaId);
        var segundo = await repositorio.ObtenerSiguienteNumeroAsync(e.TiendaId);

        Assert.Equal(100, primero.Numero);
        Assert.Equal(101, segundo.Numero);
        Assert.Equal("V001", primero.Serie);
        Assert.Equal(101, await ObtenerUltimoNumeroAsync(e.TiendaId));
    }

    [PostgresFact]
    public async Task AsignacionConcurrente_NoRepiteNumeros()
    {
        var e = await PrepararEscenarioAsync();
        await CrearCorrelativoAsync(e.Client, e.TiendaId, "V001", 1);

        var tareas = Enumerable.Range(0, 10).Select(async _ =>
        {
            using var scope = _fixture.Factory.Services.CreateScope();
            var repositorio = scope.ServiceProvider.GetRequiredService<ICorrelativoVentaRepository>();
            return await repositorio.ObtenerSiguienteNumeroAsync(e.TiendaId);
        });

        var resultados = await Task.WhenAll(tareas);
        var numeros = resultados.Select(r => r.Numero).OrderBy(n => n).ToArray();

        Assert.Equal(Enumerable.Range(1, 10).Select(n => (long)n).ToArray(), numeros);
        Assert.Equal(10, await ObtenerUltimoNumeroAsync(e.TiendaId));
    }

    [PostgresFact]
    public async Task AsignacionConConfiguracionInactiva_DevuelveConflicto()
    {
        var e = await PrepararEscenarioAsync();
        var creado = await CrearCorrelativoAsync(e.Client, e.TiendaId);
        await e.Client.PatchAsync($"/api/correlativos-venta/{creado.Id}/desactivar", null);

        using var scope = _fixture.Factory.Services.CreateScope();
        var repositorio = scope.ServiceProvider.GetRequiredService<ICorrelativoVentaRepository>();

        await Assert.ThrowsAsync<ConflictoException>(
            () => repositorio.ObtenerSiguienteNumeroAsync(e.TiendaId));
    }

    [PostgresFact]
    public async Task SiFallaLaTransaccion_SeRevierteElIncremento()
    {
        var e = await PrepararEscenarioAsync();
        var creado = await CrearCorrelativoAsync(e.Client, e.TiendaId, "V001", 100);

        using var scope = _fixture.Factory.Services.CreateScope();
        var unidadDeTrabajo = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repositorio = scope.ServiceProvider.GetRequiredService<ICorrelativoVentaRepository>();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            unidadDeTrabajo.EjecutarEnTransaccionAsync(async ct =>
            {
                var asignado = await repositorio.ObtenerSiguienteNumeroAsync(e.TiendaId, ct);
                Assert.Equal(100, asignado.Numero);
                throw new InvalidOperationException("Fallo simulado");
            }));

        Assert.Equal(creado.UltimoNumero, await ObtenerUltimoNumeroAsync(e.TiendaId));
    }

    private async Task<long> ObtenerUltimoNumeroAsync(int tiendaId)
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.CorrelativosVenta
            .AsNoTracking()
            .Where(c => c.TiendaId == tiendaId)
            .Select(c => c.UltimoNumero)
            .SingleAsync();
    }
}
