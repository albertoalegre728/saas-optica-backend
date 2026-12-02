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
public class FamiliaEndpointsTests
{
    private static long _contador = 15000000000;

    private readonly PostgresApiFixture _fixture;

    public FamiliaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoNombre() => $"Familia {Interlocked.Increment(ref _contador)}";

    private sealed record CrearFamiliaRequest(string Nombre, string? Descripcion);

    private sealed record FamiliaResponse(int Id, string Nombre, string? Descripcion, bool Activo, DateTimeOffset FechaCreacion);

    private const string Ruta = "/api/familias";

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<FamiliaResponse> CrearFamiliaAsync(HttpClient client, string nombre)
    {
        var response = await client.PostAsJsonAsync(Ruta, new CrearFamiliaRequest(nombre, "Descripción"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<FamiliaResponse>())!;
    }

    [PostgresFact]
    public async Task Post_CreaFamiliaYPersiste()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();

        var response = await client.PostAsJsonAsync(Ruta, new CrearFamiliaRequest("  " + nombre + "  ", "  Descripción  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creada = await response.Content.ReadFromJsonAsync<FamiliaResponse>();
        Assert.NotNull(creada);
        Assert.True(creada!.Id > 0);
        Assert.Equal(nombre, creada.Nombre);
        Assert.Equal("Descripción", creada.Descripcion);
        Assert.True(creada.Activo);
        Assert.NotEqual(default, creada.FechaCreacion);

        var obtenida = await client.GetFromJsonAsync<FamiliaResponse>($"{Ruta}/{creada.Id}");
        Assert.Equal(nombre, obtenida!.Nombre);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();
        await CrearFamiliaAsync(client, nombre);

        var response = await client.PostAsJsonAsync(Ruta, new CrearFamiliaRequest(nombre.ToLowerInvariant(), null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoDeInactiva_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();
        var creada = await CrearFamiliaAsync(client, nombre);
        await client.PatchAsync($"{Ruta}/{creada.Id}/desactivar", null);

        var response = await client.PostAsJsonAsync(Ruta, new CrearFamiliaRequest(nombre, null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreVacio_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new CrearFamiliaRequest("   ", null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreDemasiadoLargo_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = new string('A', 101);

        var response = await client.PostAsJsonAsync(Ruta, new CrearFamiliaRequest(nombre, null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaSinFiltroYTodosPorEstado()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var activa = await CrearFamiliaAsync(client, NuevoNombre());
        var inactiva = await CrearFamiliaAsync(client, NuevoNombre());
        await client.PatchAsync($"{Ruta}/{inactiva.Id}/desactivar", null);

        var todas = await client.GetFromJsonAsync<List<FamiliaResponse>>(Ruta);
        Assert.Contains(todas!, f => f.Id == activa.Id);
        Assert.Contains(todas!, f => f.Id == inactiva.Id);

        var activas = await client.GetFromJsonAsync<List<FamiliaResponse>>($"{Ruta}?activo=true");
        Assert.Contains(activas!, f => f.Id == activa.Id);
        Assert.DoesNotContain(activas!, f => f.Id == inactiva.Id);

        var soloInactivas = await client.GetFromJsonAsync<List<FamiliaResponse>>($"{Ruta}?activo=false");
        Assert.Contains(soloInactivas!, f => f.Id == inactiva.Id);
        Assert.DoesNotContain(soloInactivas!, f => f.Id == activa.Id);
    }

    [PostgresFact]
    public async Task Put_EditaFamilia()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creada = await CrearFamiliaAsync(client, NuevoNombre());

        var response = await client.PutAsJsonAsync($"{Ruta}/{creada.Id}", new CrearFamiliaRequest("Lentes", "Nueva descripción"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editada = await response.Content.ReadFromJsonAsync<FamiliaResponse>();
        Assert.Equal("Lentes", editada!.Nombre);
        Assert.Equal("Nueva descripción", editada.Descripcion);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creada = await CrearFamiliaAsync(client, NuevoNombre());

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creada.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<FamiliaResponse>($"{Ruta}/{creada.Id}"))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creada.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<FamiliaResponse>($"{Ruta}/{creada.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task OperacionesSobreInexistente_Devuelven404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync($"{Ruta}/99999999")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound,
            (await client.PutAsJsonAsync($"{Ruta}/99999999", new CrearFamiliaRequest("X", null))).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PatchAsync($"{Ruta}/99999999/desactivar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.PatchAsync($"{Ruta}/99999999/reactivar", null)).StatusCode);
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
        await CrearFamiliaAsync(client, nombre);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Familias.Add(Familia.Crear(nombre.ToLowerInvariant(), null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
