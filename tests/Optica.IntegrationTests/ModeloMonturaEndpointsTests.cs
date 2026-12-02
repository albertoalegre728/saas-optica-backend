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
public class ModeloMonturaEndpointsTests
{
    private static long _contador = 23000000000;

    private readonly PostgresApiFixture _fixture;

    public ModeloMonturaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoNombre() => $"Nombre {Interlocked.Increment(ref _contador)}";

    private sealed record MarcaRequest(string Nombre);

    private sealed record MarcaResponse(int Id, string Nombre, bool Activo, DateTimeOffset FechaCreacion);

    private sealed record ModeloRequest(string Nombre, int MarcaId);

    private sealed record ModeloResponse(int Id, string Nombre, int MarcaId, bool Activo, DateTimeOffset FechaCreacion);

    private const string Ruta = "/api/modelos-montura";
    private const string RutaMarcas = "/api/marcas-montura";

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<int> CrearMarcaAsync(HttpClient client, string? nombre = null)
    {
        var response = await client.PostAsJsonAsync(RutaMarcas, new MarcaRequest(nombre ?? NuevoNombre()));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<MarcaResponse>())!.Id;
    }

    private static async Task<ModeloResponse> CrearModeloAsync(HttpClient client, string nombre, int marcaId)
    {
        var response = await client.PostAsJsonAsync(Ruta, new ModeloRequest(nombre, marcaId));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ModeloResponse>())!;
    }

    [PostgresFact]
    public async Task Post_CreaModeloYPersisteConSuMarca()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaId = await CrearMarcaAsync(client);
        var nombre = NuevoNombre();

        var response = await client.PostAsJsonAsync(Ruta, new ModeloRequest("  " + nombre + "  ", marcaId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<ModeloResponse>();
        Assert.NotNull(creado);
        Assert.True(creado!.Id > 0);
        Assert.Equal(nombre, creado.Nombre);
        Assert.Equal(marcaId, creado.MarcaId);
        Assert.True(creado.Activo);
        Assert.NotEqual(default, creado.FechaCreacion);

        var obtenido = await client.GetFromJsonAsync<ModeloResponse>($"{Ruta}/{creado.Id}");
        Assert.Equal(nombre, obtenido!.Nombre);
        Assert.Equal(marcaId, obtenido.MarcaId);
    }

    [PostgresFact]
    public async Task Post_ConMarcaInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new ModeloRequest(NuevoNombre(), 99999999));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConMarcaInactiva_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaId = await CrearMarcaAsync(client);
        await client.PatchAsync($"{RutaMarcas}/{marcaId}/desactivar", null);

        var response = await client.PostAsJsonAsync(Ruta, new ModeloRequest(NuevoNombre(), marcaId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoEnLaMismaMarcaCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaId = await CrearMarcaAsync(client);
        var nombre = NuevoNombre();
        await CrearModeloAsync(client, nombre, marcaId);

        var response = await client.PostAsJsonAsync(Ruta, new ModeloRequest(nombre.ToLowerInvariant(), marcaId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_MismoNombreEnMarcasDistintas_EsPermitido()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaA = await CrearMarcaAsync(client);
        var marcaB = await CrearMarcaAsync(client);
        var nombre = NuevoNombre();

        var primero = await CrearModeloAsync(client, nombre, marcaA);
        var segundo = await CrearModeloAsync(client, nombre, marcaB);

        Assert.Equal(nombre, primero.Nombre);
        Assert.Equal(nombre, segundo.Nombre);
        Assert.NotEqual(primero.Id, segundo.Id);
    }

    [PostgresFact]
    public async Task Post_ConNombreVacio_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaId = await CrearMarcaAsync(client);

        var response = await client.PostAsJsonAsync(Ruta, new ModeloRequest("   ", marcaId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_FiltraPorEstadoYPorMarca()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaA = await CrearMarcaAsync(client);
        var marcaB = await CrearMarcaAsync(client);
        var activo = await CrearModeloAsync(client, NuevoNombre(), marcaA);
        var inactivo = await CrearModeloAsync(client, NuevoNombre(), marcaA);
        var otro = await CrearModeloAsync(client, NuevoNombre(), marcaB);
        await client.PatchAsync($"{Ruta}/{inactivo.Id}/desactivar", null);

        var activosA = await client.GetFromJsonAsync<List<ModeloResponse>>($"{Ruta}?activo=true&marcaId={marcaA}");
        Assert.Contains(activosA!, m => m.Id == activo.Id);
        Assert.DoesNotContain(activosA!, m => m.Id == inactivo.Id);

        var deMarcaA = await client.GetFromJsonAsync<List<ModeloResponse>>($"{Ruta}?marcaId={marcaA}");
        Assert.All(deMarcaA!, m => Assert.Equal(marcaA, m.MarcaId));
        Assert.DoesNotContain(deMarcaA!, m => m.Id == otro.Id);

        var inactivosA = await client.GetFromJsonAsync<List<ModeloResponse>>($"{Ruta}?activo=false&marcaId={marcaA}");
        Assert.Contains(inactivosA!, m => m.Id == inactivo.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.GetAsync($"{Ruta}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EditaNombreYMarcaSinCambiarEstadoNiFecha()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaA = await CrearMarcaAsync(client);
        var marcaB = await CrearMarcaAsync(client);
        var creado = await CrearModeloAsync(client, NuevoNombre(), marcaA);
        await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null);
        var inicial = await client.GetFromJsonAsync<ModeloResponse>($"{Ruta}/{creado.Id}");
        var nuevo = NuevoNombre();

        var response = await client.PutAsJsonAsync($"{Ruta}/{creado.Id}", new ModeloRequest(nuevo, marcaB));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<ModeloResponse>();
        Assert.Equal(nuevo, editado!.Nombre);
        Assert.Equal(marcaB, editado.MarcaId);
        Assert.False(editado.Activo);
        Assert.Equal(inicial!.FechaCreacion, editado.FechaCreacion);
    }

    [PostgresFact]
    public async Task Put_ConMarcaInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaId = await CrearMarcaAsync(client);
        var creado = await CrearModeloAsync(client, NuevoNombre(), marcaId);

        var response = await client.PutAsJsonAsync($"{Ruta}/{creado.Id}", new ModeloRequest(NuevoNombre(), 99999999));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_NombreDuplicadoEnMarcaDestino_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaId = await CrearMarcaAsync(client);
        var nombre = NuevoNombre();
        await CrearModeloAsync(client, nombre, marcaId);
        var segundo = await CrearModeloAsync(client, NuevoNombre(), marcaId);

        var response = await client.PutAsJsonAsync($"{Ruta}/{segundo.Id}", new ModeloRequest(nombre.ToLowerInvariant(), marcaId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaIdempotentePreservandoFecha()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaId = await CrearMarcaAsync(client);
        var creado = await CrearModeloAsync(client, NuevoNombre(), marcaId);
        var inicial = await client.GetFromJsonAsync<ModeloResponse>($"{Ruta}/{creado.Id}");

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        var desactivado = await client.GetFromJsonAsync<ModeloResponse>($"{Ruta}/{creado.Id}");
        Assert.False(desactivado!.Activo);
        Assert.Equal(inicial!.FechaCreacion, desactivado.FechaCreacion);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<ModeloResponse>($"{Ruta}/{creado.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task Reactivar_ConMarcaInactiva_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaId = await CrearMarcaAsync(client);
        var creado = await CrearModeloAsync(client, NuevoNombre(), marcaId);
        await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null);
        await client.PatchAsync($"{RutaMarcas}/{marcaId}/desactivar", null);

        var response = await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task UnicidadCompuesta_EstaEnPostgres()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var marcaId = await CrearMarcaAsync(client);
        var nombre = NuevoNombre();
        await CrearModeloAsync(client, nombre, marcaId);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.ModelosMontura.Add(ModeloMontura.Crear(nombre.ToLowerInvariant(), marcaId, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task FkHaciaMarcaMontura_ImpideMarcaInexistente()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.ModelosMontura.Add(ModeloMontura.Crear(NuevoNombre(), 99999999, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync(Ruta);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenExpirado_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenExpirado(_fixture.UsuarioActivoId));

        var response = await client.GetAsync(Ruta);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
