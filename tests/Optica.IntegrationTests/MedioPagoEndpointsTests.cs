using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Application.MediosPago;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class MedioPagoEndpointsTests
{
    private static long _contador = 90000000;

    private readonly PostgresApiFixture _fixture;

    public MedioPagoEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoNombre() => $"Medio {Interlocked.Increment(ref _contador)}";

    private sealed record MedioRequest(string Nombre);

    private sealed record MedioResponse(
        int Id, string Nombre, bool Activo, DateTimeOffset FechaCreacion);

    private const string Ruta = "/api/medios-pago";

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

    private static async Task<MedioResponse> CrearMedioAsync(
        HttpClient client, string nombre)
    {
        var response = await client.PostAsJsonAsync(Ruta, new MedioRequest(nombre));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<MedioResponse>())!;
    }

    [PostgresFact]
    public async Task CargaInicial_ContieneLosTreceMedios()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        foreach (var nombre in MedioPagoSeeder.NombresIniciales)
        {
            var cantidad = await db.MediosPago.CountAsync(m =>
                m.Nombre.ToLower() == nombre.ToLower());
            Assert.Equal(1, cantidad);
        }
    }

    [PostgresFact]
    public async Task CargaInicial_EsIdempotente()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<MedioPagoSeeder>();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        await seeder.SembrarAsync();
        await seeder.SembrarAsync();

        foreach (var nombre in MedioPagoSeeder.NombresIniciales)
        {
            var cantidad = await db.MediosPago.CountAsync(m =>
                m.Nombre.ToLower() == nombre.ToLower());
            Assert.Equal(1, cantidad);
        }
    }

    [PostgresFact]
    public async Task Post_CreaMedioNormalizadoYActivo()
    {
        var client = await CrearClientePlataformaAsync();
        var nombre = NuevoNombre();

        var response = await client.PostAsJsonAsync(
            Ruta, new MedioRequest($"  {nombre}  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<MedioResponse>();
        Assert.NotNull(creado);
        Assert.Equal(nombre, creado!.Nombre);
        Assert.True(creado.Activo);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entidad = await db.MediosPago.SingleAsync(m => m.Id == creado.Id);
        Assert.Equal(nombre, entidad.Nombre);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClientePlataformaAsync();
        var nombre = NuevoNombre();
        await client.PostAsJsonAsync(Ruta, new MedioRequest(nombre));

        var response = await client.PostAsJsonAsync(
            Ruta, new MedioRequest($"  {nombre.ToUpperInvariant()}  "));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_NombreVacio_Devuelve400()
    {
        var client = await CrearClientePlataformaAsync();

        var response = await client.PostAsJsonAsync(Ruta, new MedioRequest("   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var client = await CrearClientePlataformaAsync();
        var activo = await CrearMedioAsync(client, NuevoNombre());
        var inactivo = await CrearMedioAsync(client, NuevoNombre());
        await client.PatchAsync($"{Ruta}/{inactivo.Id}/desactivar", null);

        var todos = await client.GetFromJsonAsync<List<MedioResponse>>(Ruta);
        var activos = await client.GetFromJsonAsync<List<MedioResponse>>($"{Ruta}?activo=true");
        var inactivos = await client.GetFromJsonAsync<List<MedioResponse>>($"{Ruta}?activo=false");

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
        var creado = await CrearMedioAsync(client, NuevoNombre());
        var nuevo = NuevoNombre();

        var response = await client.PutAsJsonAsync(
            $"{Ruta}/{creado.Id}", new MedioRequest($"  {nuevo}  "));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<MedioResponse>();
        Assert.Equal(nuevo, editado!.Nombre);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaSinEliminar()
    {
        var client = await CrearClientePlataformaAsync();
        var creado = await CrearMedioAsync(client, NuevoNombre());

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<MedioResponse>($"{Ruta}/{creado.Id}"))!.Activo);

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            Assert.True(await db.MediosPago.AnyAsync(m => m.Id == creado.Id));
        }

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<MedioResponse>($"{Ruta}/{creado.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task EscrituraConTokenDeOrganizacion_Devuelve403()
    {
        var client = CrearClienteOrganizacion();

        var response = await client.PostAsJsonAsync(Ruta, new MedioRequest(NuevoNombre()));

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
        await client.PostAsJsonAsync(Ruta, new MedioRequest(nombre));

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.MediosPago.Add(MedioPago.Crear(nombre.ToUpperInvariant(), DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
