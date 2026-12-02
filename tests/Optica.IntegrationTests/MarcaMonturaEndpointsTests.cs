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
public class MarcaMonturaEndpointsTests
{
    private static long _contador = 22000000000;

    private readonly PostgresApiFixture _fixture;

    public MarcaMonturaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoNombre() => $"Marca {Interlocked.Increment(ref _contador)}";

    private sealed record MarcaRequest(string Nombre);

    private sealed record MarcaResponse(int Id, string Nombre, bool Activo, DateTimeOffset FechaCreacion);

    private const string Ruta = "/api/marcas-montura";

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<MarcaResponse> CrearMarcaAsync(HttpClient client, string nombre)
    {
        var response = await client.PostAsJsonAsync(Ruta, new MarcaRequest(nombre));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<MarcaResponse>())!;
    }

    [PostgresFact]
    public async Task Post_CreaMarcaYPersiste()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();

        var response = await client.PostAsJsonAsync(Ruta, new MarcaRequest("  " + nombre + "  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<MarcaResponse>();
        Assert.NotNull(creado);
        Assert.True(creado!.Id > 0);
        Assert.Equal(nombre, creado.Nombre);
        Assert.True(creado.Activo);
        Assert.NotEqual(default, creado.FechaCreacion);

        var obtenido = await client.GetFromJsonAsync<MarcaResponse>($"{Ruta}/{creado.Id}");
        Assert.Equal(nombre, obtenido!.Nombre);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();
        await CrearMarcaAsync(client, nombre);

        var response = await client.PostAsJsonAsync(Ruta, new MarcaRequest(nombre.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_NombreDeMarcaInactiva_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();
        var creado = await CrearMarcaAsync(client, nombre);
        await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null);

        var response = await client.PostAsJsonAsync(Ruta, new MarcaRequest(nombre.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreVacio_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new MarcaRequest("   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreDemasiadoLargo_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new MarcaRequest(new string('A', 46)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaSinFiltroYTodosPorEstado()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var activo = await CrearMarcaAsync(client, NuevoNombre());
        var inactivo = await CrearMarcaAsync(client, NuevoNombre());
        await client.PatchAsync($"{Ruta}/{inactivo.Id}/desactivar", null);

        var todos = await client.GetFromJsonAsync<List<MarcaResponse>>(Ruta);
        Assert.Contains(todos!, m => m.Id == activo.Id);
        Assert.Contains(todos!, m => m.Id == inactivo.Id);

        var activos = await client.GetFromJsonAsync<List<MarcaResponse>>($"{Ruta}?activo=true");
        Assert.Contains(activos!, m => m.Id == activo.Id);
        Assert.DoesNotContain(activos!, m => m.Id == inactivo.Id);

        var inactivos = await client.GetFromJsonAsync<List<MarcaResponse>>($"{Ruta}?activo=false");
        Assert.Contains(inactivos!, m => m.Id == inactivo.Id);
        Assert.DoesNotContain(inactivos!, m => m.Id == activo.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.GetAsync($"{Ruta}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EditaMarcaSinCambiarEstadoNiFecha()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creado = await CrearMarcaAsync(client, NuevoNombre());
        await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null);
        var inicial = await client.GetFromJsonAsync<MarcaResponse>($"{Ruta}/{creado.Id}");
        var nuevo = NuevoNombre();

        var response = await client.PutAsJsonAsync($"{Ruta}/{creado.Id}", new MarcaRequest(nuevo));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<MarcaResponse>();
        Assert.Equal(nuevo, editado!.Nombre);
        Assert.False(editado.Activo);
        Assert.Equal(inicial!.FechaCreacion, editado.FechaCreacion);
    }

    [PostgresFact]
    public async Task Put_Inexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PutAsJsonAsync($"{Ruta}/99999999", new MarcaRequest("X"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_NombreDuplicado_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var primero = await CrearMarcaAsync(client, NuevoNombre());
        var segundo = await CrearMarcaAsync(client, NuevoNombre());

        var response = await client.PutAsJsonAsync($"{Ruta}/{segundo.Id}", new MarcaRequest(primero.Nombre.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaIdempotentePreservandoFecha()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creado = await CrearMarcaAsync(client, NuevoNombre());
        var inicial = await client.GetFromJsonAsync<MarcaResponse>($"{Ruta}/{creado.Id}");

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        var desactivado = await client.GetFromJsonAsync<MarcaResponse>($"{Ruta}/{creado.Id}");
        Assert.False(desactivado!.Activo);
        Assert.Equal(inicial!.FechaCreacion, desactivado.FechaCreacion);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<MarcaResponse>($"{Ruta}/{creado.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync(Ruta);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenInvalido_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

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

    [PostgresFact]
    public async Task UnicidadCaseInsensitive_EstaEnPostgres()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();
        await CrearMarcaAsync(client, nombre);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.MarcasMontura.Add(MarcaMontura.Crear(nombre.ToLowerInvariant(), DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
