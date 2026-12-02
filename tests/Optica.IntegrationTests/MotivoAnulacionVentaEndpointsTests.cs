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
public class MotivoAnulacionVentaEndpointsTests
{
    private static long _contador = 91000000;

    private readonly PostgresApiFixture _fixture;

    public MotivoAnulacionVentaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoNombre() => $"Motivo {Interlocked.Increment(ref _contador)}";

    private sealed record MotivoRequest(string Nombre);

    private sealed record MotivoResponse(
        int Id, string Nombre, bool Activo, DateTimeOffset FechaCreacion);

    private const string Ruta = "/api/motivos-anulacion-venta";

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

    private static async Task<MotivoResponse> CrearMotivoAsync(
        HttpClient client, string nombre)
    {
        var response = await client.PostAsJsonAsync(Ruta, new MotivoRequest(nombre));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<MotivoResponse>())!;
    }

    [PostgresFact]
    public async Task Post_CreaMotivoNormalizadoYActivo()
    {
        var client = await CrearClientePlataformaAsync();
        var nombre = NuevoNombre();

        var response = await client.PostAsJsonAsync(
            Ruta, new MotivoRequest($"  {nombre}  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<MotivoResponse>();
        Assert.NotNull(creado);
        Assert.Equal(nombre, creado!.Nombre);
        Assert.True(creado.Activo);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entidad = await db.MotivosAnulacionVenta.SingleAsync(m => m.Id == creado.Id);
        Assert.Equal(nombre, entidad.Nombre);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClientePlataformaAsync();
        var nombre = NuevoNombre();
        await CrearMotivoAsync(client, nombre);

        var response = await client.PostAsJsonAsync(
            Ruta, new MotivoRequest($"  {nombre.ToUpperInvariant()}  "));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_NombreVacio_Devuelve400()
    {
        var client = await CrearClientePlataformaAsync();

        var response = await client.PostAsJsonAsync(Ruta, new MotivoRequest("   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var client = await CrearClientePlataformaAsync();
        var activo = await CrearMotivoAsync(client, NuevoNombre());
        var inactivo = await CrearMotivoAsync(client, NuevoNombre());
        await client.PatchAsync($"{Ruta}/{inactivo.Id}/desactivar", null);

        var todos = await client.GetFromJsonAsync<List<MotivoResponse>>(Ruta);
        var activos = await client.GetFromJsonAsync<List<MotivoResponse>>($"{Ruta}?activo=true");
        var inactivos = await client.GetFromJsonAsync<List<MotivoResponse>>($"{Ruta}?activo=false");

        Assert.Contains(todos!, m => m.Id == activo.Id);
        Assert.Contains(todos!, m => m.Id == inactivo.Id);
        Assert.Contains(activos!, m => m.Id == activo.Id);
        Assert.DoesNotContain(activos!, m => m.Id == inactivo.Id);
        Assert.Contains(inactivos!, m => m.Id == inactivo.Id);
        Assert.DoesNotContain(inactivos!, m => m.Id == activo.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClientePlataformaAsync();

        var response = await client.GetAsync($"{Ruta}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EditaNombre()
    {
        var client = await CrearClientePlataformaAsync();
        var creado = await CrearMotivoAsync(client, NuevoNombre());
        var nuevo = NuevoNombre();

        var response = await client.PutAsJsonAsync(
            $"{Ruta}/{creado.Id}", new MotivoRequest($"  {nuevo}  "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<MotivoResponse>();
        Assert.Equal(nuevo, editado!.Nombre);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaSinEliminar()
    {
        var client = await CrearClientePlataformaAsync();
        var creado = await CrearMotivoAsync(client, NuevoNombre());

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<MotivoResponse>($"{Ruta}/{creado.Id}"))!.Activo);

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.MotivosAnulacionVenta.AnyAsync(m => m.Id == creado.Id));
        }

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<MotivoResponse>($"{Ruta}/{creado.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task EscrituraConTokenDeOrganizacion_Devuelve403()
    {
        var client = CrearClienteOrganizacion();

        var response = await client.PostAsJsonAsync(Ruta, new MotivoRequest(NuevoNombre()));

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
    public async Task UnicidadCaseInsensitive_EstaEnPostgres()
    {
        var client = await CrearClientePlataformaAsync();
        var nombre = NuevoNombre();
        await CrearMotivoAsync(client, nombre);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.MotivosAnulacionVenta.Add(
            MotivoAnulacionVenta.Crear(nombre.ToUpperInvariant(), DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
