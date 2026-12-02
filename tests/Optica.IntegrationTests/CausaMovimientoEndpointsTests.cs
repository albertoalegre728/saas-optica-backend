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
public class CausaMovimientoEndpointsTests
{
    private static long _contador = 70000000;

    private readonly PostgresApiFixture _fixture;

    public CausaMovimientoEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoTexto(string prefijo) =>
        $"{prefijo}-{Interlocked.Increment(ref _contador)}";

    private sealed record CausaRequest(string Descripcion);

    private sealed record CausaResponse(int Id, string Descripcion, bool Activo);

    private const string Ruta = "/api/causas-movimiento";

    private async Task<HttpClient> CrearClientePlataformaAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private HttpClient CrearClienteOrganizacion()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenOrganizacion(1));
        return client;
    }

    private static async Task<CausaResponse> CrearCausaAsync(
        HttpClient client, string descripcion)
    {
        var response = await client.PostAsJsonAsync(Ruta, new CausaRequest(descripcion));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<CausaResponse>())!;
    }

    [PostgresFact]
    public async Task Post_CreaCausaNormalizadaYActiva()
    {
        var client = await CrearClientePlataformaAsync();
        var descripcion = NuevoTexto("Compra directa");

        var response = await client.PostAsJsonAsync(
            Ruta, new CausaRequest($"  {descripcion.ToLowerInvariant()}  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creada = await response.Content.ReadFromJsonAsync<CausaResponse>();
        Assert.NotNull(creada);
        Assert.Equal(descripcion.ToUpperInvariant(), creada!.Descripcion);
        Assert.True(creada.Activo);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entidad = await db.CausasMovimiento.SingleAsync(c => c.Id == creada.Id);
        Assert.Equal(descripcion.ToUpperInvariant(), entidad.Descripcion);
    }

    [PostgresFact]
    public async Task Post_DescripcionDuplicadaNormalizada_Devuelve409()
    {
        var client = await CrearClientePlataformaAsync();
        var descripcion = NuevoTexto("Compra directa");
        await CrearCausaAsync(client, descripcion);

        var response = await client.PostAsJsonAsync(
            Ruta, new CausaRequest($"  {descripcion.ToLowerInvariant()}  "));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_DescripcionDuplicadaDeCausaInactiva_Devuelve409()
    {
        var client = await CrearClientePlataformaAsync();
        var descripcion = NuevoTexto("Merma");
        var creada = await CrearCausaAsync(client, descripcion);
        await client.PatchAsync($"{Ruta}/{creada.Id}/desactivar", null);

        var response = await client.PostAsJsonAsync(
            Ruta, new CausaRequest(descripcion.ToUpperInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConDescripcionVacia_Devuelve400()
    {
        var client = await CrearClientePlataformaAsync();

        var response = await client.PostAsJsonAsync(Ruta, new CausaRequest("   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var client = await CrearClientePlataformaAsync();
        var activa = await CrearCausaAsync(client, NuevoTexto("Compra"));
        var inactiva = await CrearCausaAsync(client, NuevoTexto("Merma"));
        await client.PatchAsync($"{Ruta}/{inactiva.Id}/desactivar", null);

        var todas = await client.GetFromJsonAsync<List<CausaResponse>>(Ruta);
        var activas = await client.GetFromJsonAsync<List<CausaResponse>>($"{Ruta}?activo=true");
        var inactivas = await client.GetFromJsonAsync<List<CausaResponse>>($"{Ruta}?activo=false");

        Assert.Contains(todas!, c => c.Id == activa.Id);
        Assert.Contains(todas!, c => c.Id == inactiva.Id);
        Assert.Contains(activas!, c => c.Id == activa.Id);
        Assert.DoesNotContain(activas!, c => c.Id == inactiva.Id);
        Assert.Contains(inactivas!, c => c.Id == inactiva.Id);
        Assert.DoesNotContain(inactivas!, c => c.Id == activa.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClientePlataformaAsync();

        var response = await client.GetAsync($"{Ruta}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EditaDescripcion()
    {
        var client = await CrearClientePlataformaAsync();
        var creada = await CrearCausaAsync(client, NuevoTexto("Compra"));
        var nueva = NuevoTexto("Venta");

        var response = await client.PutAsJsonAsync(
            $"{Ruta}/{creada.Id}", new CausaRequest($"  {nueva.ToLowerInvariant()}  "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editada = await response.Content.ReadFromJsonAsync<CausaResponse>();
        Assert.Equal(nueva.ToUpperInvariant(), editada!.Descripcion);
        Assert.True(editada.Activo);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaSinEliminar()
    {
        var client = await CrearClientePlataformaAsync();
        var creada = await CrearCausaAsync(client, NuevoTexto("Ajuste"));

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta}/{creada.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<CausaResponse>($"{Ruta}/{creada.Id}"))!.Activo);

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.CausasMovimiento.AnyAsync(c => c.Id == creada.Id));
        }

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta}/{creada.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<CausaResponse>($"{Ruta}/{creada.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task EscrituraConTokenDeOrganizacion_Devuelve403()
    {
        var client = CrearClienteOrganizacion();

        var response = await client.PostAsJsonAsync(
            Ruta, new CausaRequest(NuevoTexto("Compra")));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task LecturaConTokenDeOrganizacion_EsPermitida()
    {
        var client = CrearClienteOrganizacion();

        var response = await client.GetAsync(Ruta);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [PostgresFact]
    public async Task SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync(Ruta);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task UnicidadGlobalDeDescripcion_EstaEnPostgres()
    {
        var client = await CrearClientePlataformaAsync();
        var descripcion = NuevoTexto("Compra").ToUpperInvariant();
        await CrearCausaAsync(client, descripcion);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.CausasMovimiento.Add(CausaMovimiento.Crear(descripcion));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
