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
public class TratamientoLunaEndpointsTests
{
    private static long _contador = 21000000000;

    private readonly PostgresApiFixture _fixture;

    public TratamientoLunaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoNombre() => $"Tratamiento {Interlocked.Increment(ref _contador)}";

    private sealed record TratamientoRequest(string Nombre, string? Descripcion);

    private sealed record TratamientoResponse(int Id, string Nombre, string? Descripcion, bool Activo, DateTimeOffset FechaCreacion);

    private const string Ruta = "/api/tratamientos-luna";

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<TratamientoResponse> CrearTratamientoAsync(HttpClient client, string nombre, string? descripcion = null)
    {
        var response = await client.PostAsJsonAsync(Ruta, new TratamientoRequest(nombre, descripcion));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TratamientoResponse>())!;
    }

    [PostgresFact]
    public async Task Post_CreaTratamientoYPersiste()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();

        var response = await client.PostAsJsonAsync(Ruta, new TratamientoRequest("  " + nombre + "  ", "  Descripción  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<TratamientoResponse>();
        Assert.NotNull(creado);
        Assert.True(creado!.Id > 0);
        Assert.Equal(nombre, creado.Nombre);
        Assert.Equal("Descripción", creado.Descripcion);
        Assert.True(creado.Activo);
        Assert.NotEqual(default, creado.FechaCreacion);

        var obtenido = await client.GetFromJsonAsync<TratamientoResponse>($"{Ruta}/{creado.Id}");
        Assert.Equal(nombre, obtenido!.Nombre);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var nombre = NuevoNombre();
        await CrearTratamientoAsync(client, nombre);

        var response = await client.PostAsJsonAsync(Ruta, new TratamientoRequest(nombre.ToLowerInvariant(), null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_NombreDuplicadoConAcentoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var sufijo = Interlocked.Increment(ref _contador);
        await CrearTratamientoAsync(client, $"Tratamiento {sufijo}");

        var response = await client.PostAsJsonAsync(Ruta, new TratamientoRequest($"tratamiento {sufijo}", null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreVacio_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new TratamientoRequest("   ", null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConNombreDemasiadoLargo_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new TratamientoRequest(new string('A', 46), null));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConDescripcionDemasiadoLarga_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new TratamientoRequest(NuevoNombre(), new string('A', 46)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaSinFiltroYTodosPorEstado()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var activo = await CrearTratamientoAsync(client, NuevoNombre());
        var inactivo = await CrearTratamientoAsync(client, NuevoNombre());
        await client.PatchAsync($"{Ruta}/{inactivo.Id}/desactivar", null);

        var todos = await client.GetFromJsonAsync<List<TratamientoResponse>>(Ruta);
        Assert.Contains(todos!, t => t.Id == activo.Id);
        Assert.Contains(todos!, t => t.Id == inactivo.Id);

        var activos = await client.GetFromJsonAsync<List<TratamientoResponse>>($"{Ruta}?activo=true");
        Assert.Contains(activos!, t => t.Id == activo.Id);
        Assert.DoesNotContain(activos!, t => t.Id == inactivo.Id);

        var inactivos = await client.GetFromJsonAsync<List<TratamientoResponse>>($"{Ruta}?activo=false");
        Assert.Contains(inactivos!, t => t.Id == inactivo.Id);
        Assert.DoesNotContain(inactivos!, t => t.Id == activo.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.GetAsync($"{Ruta}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EditaTratamientoSinCambiarEstadoNiFecha()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creado = await CrearTratamientoAsync(client, NuevoNombre());
        await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null);
        var inicial = await client.GetFromJsonAsync<TratamientoResponse>($"{Ruta}/{creado.Id}");
        var nuevo = NuevoNombre();

        var response = await client.PutAsJsonAsync($"{Ruta}/{creado.Id}", new TratamientoRequest(nuevo, "Nueva descripción"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<TratamientoResponse>();
        Assert.Equal(nuevo, editado!.Nombre);
        Assert.False(editado.Activo);
        Assert.Equal(inicial!.FechaCreacion, editado.FechaCreacion);
    }

    [PostgresFact]
    public async Task Put_Inexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PutAsJsonAsync($"{Ruta}/99999999", new TratamientoRequest("X", null));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_NombreDuplicado_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var primero = await CrearTratamientoAsync(client, NuevoNombre());
        var segundo = await CrearTratamientoAsync(client, NuevoNombre());

        var response = await client.PutAsJsonAsync($"{Ruta}/{segundo.Id}", new TratamientoRequest(primero.Nombre.ToLowerInvariant(), null));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaIdempotentePreservandoFecha()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creado = await CrearTratamientoAsync(client, NuevoNombre());
        var inicial = await client.GetFromJsonAsync<TratamientoResponse>($"{Ruta}/{creado.Id}");

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        var desactivado = await client.GetFromJsonAsync<TratamientoResponse>($"{Ruta}/{creado.Id}");
        Assert.False(desactivado!.Activo);
        Assert.Equal(inicial!.FechaCreacion, desactivado.FechaCreacion);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<TratamientoResponse>($"{Ruta}/{creado.Id}"))!.Activo);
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
        await CrearTratamientoAsync(client, nombre);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.TratamientosLuna.Add(TratamientoLuna.Crear(nombre.ToLowerInvariant(), null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
