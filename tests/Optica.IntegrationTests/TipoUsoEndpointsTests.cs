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
public class TipoUsoEndpointsTests
{
    private static long _contador = 16000000000;

    private readonly PostgresApiFixture _fixture;

    public TipoUsoEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoNombre() => $"Uso {Interlocked.Increment(ref _contador)}";

    private sealed record TipoUsoRequest(string Nombre);

    private sealed record TipoUsoResponse(int Id, string Nombre, bool Activo, DateTimeOffset FechaCreacion);

    private const string Ruta = "/api/tipos-uso";

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<TipoUsoResponse> CrearTipoUsoAsync(HttpClient client, string nombre)
    {
        var response = await client.PostAsJsonAsync(Ruta, new TipoUsoRequest(nombre));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TipoUsoResponse>())!;
    }

    [PostgresFact]
    public async Task Post_CreaTipoUsoYPersiste()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();

        var response = await client.PostAsJsonAsync(Ruta, new TipoUsoRequest("  " + nombre + "  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<TipoUsoResponse>();
        Assert.NotNull(creado);
        Assert.True(creado!.Id > 0);
        Assert.Equal(nombre, creado.Nombre);
        Assert.True(creado.Activo);
        Assert.NotEqual(default, creado.FechaCreacion);

        var obtenido = await client.GetFromJsonAsync<TipoUsoResponse>($"{Ruta}/{creado.Id}");
        Assert.Equal(nombre, obtenido!.Nombre);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();
        await CrearTipoUsoAsync(client, nombre);

        var response = await client.PostAsJsonAsync(Ruta, new TipoUsoRequest(nombre.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreVacio_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new TipoUsoRequest("   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreDemasiadoLargo_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new TipoUsoRequest(new string('A', 46)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaSinFiltroYTodosPorEstado()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var activa = await CrearTipoUsoAsync(client, NuevoNombre());
        var inactiva = await CrearTipoUsoAsync(client, NuevoNombre());
        await client.PatchAsync($"{Ruta}/{inactiva.Id}/desactivar", null);

        var todas = await client.GetFromJsonAsync<List<TipoUsoResponse>>(Ruta);
        Assert.Contains(todas!, t => t.Id == activa.Id);
        Assert.Contains(todas!, t => t.Id == inactiva.Id);

        var activas = await client.GetFromJsonAsync<List<TipoUsoResponse>>($"{Ruta}?activo=true");
        Assert.Contains(activas!, t => t.Id == activa.Id);
        Assert.DoesNotContain(activas!, t => t.Id == inactiva.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.GetAsync($"{Ruta}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EditaTipoUso()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creado = await CrearTipoUsoAsync(client, NuevoNombre());
        var nuevo = NuevoNombre();

        var response = await client.PutAsJsonAsync($"{Ruta}/{creado.Id}", new TipoUsoRequest(nuevo));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<TipoUsoResponse>();
        Assert.Equal(nuevo, editado!.Nombre);
    }

    [PostgresFact]
    public async Task Put_Inexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PutAsJsonAsync($"{Ruta}/99999999", new TipoUsoRequest("X"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_NombreDuplicado_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var primero = await CrearTipoUsoAsync(client, NuevoNombre());
        var segundo = await CrearTipoUsoAsync(client, NuevoNombre());

        var response = await client.PutAsJsonAsync($"{Ruta}/{segundo.Id}", new TipoUsoRequest(primero.Nombre.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creado = await CrearTipoUsoAsync(client, NuevoNombre());

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<TipoUsoResponse>($"{Ruta}/{creado.Id}"))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<TipoUsoResponse>($"{Ruta}/{creado.Id}"))!.Activo);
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
        await CrearTipoUsoAsync(client, nombre);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TiposUso.Add(TipoUso.Crear(nombre.ToLowerInvariant(), DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
