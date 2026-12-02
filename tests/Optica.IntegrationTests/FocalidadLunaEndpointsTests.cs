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
public class FocalidadLunaEndpointsTests
{
    private static long _contador = 17000000000;

    private readonly PostgresApiFixture _fixture;

    public FocalidadLunaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoNombre() => $"Focal {Interlocked.Increment(ref _contador)}";

    private sealed record FocalidadRequest(string Nombre, string? Descripcion);

    private sealed record FocalidadResponse(int Id, string Nombre, string? Descripcion, bool Activo, DateTimeOffset FechaCreacion);

    private const string Ruta = "/api/focalidades-luna";

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<FocalidadResponse> CrearFocalidadAsync(HttpClient client, string nombre, string? descripcion = null)
    {
        var response = await client.PostAsJsonAsync(Ruta, new FocalidadRequest(nombre, descripcion));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<FocalidadResponse>())!;
    }

    [PostgresFact]
    public async Task Post_CreaFocalidadYPersiste()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();

        var response = await client.PostAsJsonAsync(Ruta, new FocalidadRequest("  " + nombre + "  ", "  Descripción  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creada = await response.Content.ReadFromJsonAsync<FocalidadResponse>();
        Assert.NotNull(creada);
        Assert.True(creada!.Id > 0);
        Assert.Equal(nombre, creada.Nombre);
        Assert.Equal("Descripción", creada.Descripcion);
        Assert.True(creada.Activo);
        Assert.NotEqual(default, creada.FechaCreacion);

        var obtenida = await client.GetFromJsonAsync<FocalidadResponse>($"{Ruta}/{creada.Id}");
        Assert.Equal(nombre, obtenida!.Nombre);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();
        await CrearFocalidadAsync(client, nombre);

        var response = await client.PostAsJsonAsync(Ruta, new FocalidadRequest(nombre.ToLowerInvariant(), null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreVacio_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new FocalidadRequest("   ", null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreDemasiadoLargo_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new FocalidadRequest(new string('A', 46), null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConDescripcionDemasiadoLarga_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new FocalidadRequest(NuevoNombre(), new string('A', 46)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaSinFiltroYTodosPorEstado()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var activa = await CrearFocalidadAsync(client, NuevoNombre());
        var inactiva = await CrearFocalidadAsync(client, NuevoNombre());
        await client.PatchAsync($"{Ruta}/{inactiva.Id}/desactivar", null);

        var todas = await client.GetFromJsonAsync<List<FocalidadResponse>>(Ruta);
        Assert.Contains(todas!, f => f.Id == activa.Id);
        Assert.Contains(todas!, f => f.Id == inactiva.Id);

        var activas = await client.GetFromJsonAsync<List<FocalidadResponse>>($"{Ruta}?activo=true");
        Assert.Contains(activas!, f => f.Id == activa.Id);
        Assert.DoesNotContain(activas!, f => f.Id == inactiva.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.GetAsync($"{Ruta}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EditaFocalidad()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creada = await CrearFocalidadAsync(client, NuevoNombre());
        var nuevo = NuevoNombre();

        var response = await client.PutAsJsonAsync($"{Ruta}/{creada.Id}", new FocalidadRequest(nuevo, "Nueva descripción"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editada = await response.Content.ReadFromJsonAsync<FocalidadResponse>();
        Assert.Equal(nuevo, editada!.Nombre);
        Assert.Equal("Nueva descripción", editada.Descripcion);
    }

    [PostgresFact]
    public async Task Put_Inexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PutAsJsonAsync($"{Ruta}/99999999", new FocalidadRequest("X", null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_NombreDuplicado_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var primero = await CrearFocalidadAsync(client, NuevoNombre());
        var segundo = await CrearFocalidadAsync(client, NuevoNombre());

        var response = await client.PutAsJsonAsync($"{Ruta}/{segundo.Id}", new FocalidadRequest(primero.Nombre.ToLowerInvariant(), null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creada = await CrearFocalidadAsync(client, NuevoNombre());

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creada.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<FocalidadResponse>($"{Ruta}/{creada.Id}"))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creada.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<FocalidadResponse>($"{Ruta}/{creada.Id}"))!.Activo);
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
        await CrearFocalidadAsync(client, nombre);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.FocalidadesLuna.Add(FocalidadLuna.Crear(nombre.ToLowerInvariant(), null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
