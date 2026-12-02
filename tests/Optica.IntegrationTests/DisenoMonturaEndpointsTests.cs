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
public class DisenoMonturaEndpointsTests
{
    private static long _contador = 24000000000;

    private readonly PostgresApiFixture _fixture;

    public DisenoMonturaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevaDescripcion() => $"Diseno {Interlocked.Increment(ref _contador)}";

    private sealed record DisenoRequest(string Descripcion);

    private sealed record DisenoResponse(int Id, string Descripcion, bool Activo, DateTimeOffset FechaCreacion);

    private const string Ruta = "/api/disenos-montura";

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<DisenoResponse> CrearDisenoAsync(HttpClient client, string descripcion)
    {
        var response = await client.PostAsJsonAsync(Ruta, new DisenoRequest(descripcion));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<DisenoResponse>())!;
    }

    [PostgresFact]
    public async Task Post_CreaDisenoYPersiste()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var descripcion = NuevaDescripcion();

        var response = await client.PostAsJsonAsync(Ruta, new DisenoRequest("  " + descripcion + "  "));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<DisenoResponse>();
        Assert.NotNull(creado);
        Assert.True(creado!.Id > 0);
        Assert.Equal(descripcion, creado.Descripcion);
        Assert.True(creado.Activo);
        Assert.NotEqual(default, creado.FechaCreacion);

        var obtenido = await client.GetFromJsonAsync<DisenoResponse>($"{Ruta}/{creado.Id}");
        Assert.Equal(descripcion, obtenido!.Descripcion);
    }

    [PostgresFact]
    public async Task Post_DescripcionDuplicadaCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var descripcion = NuevaDescripcion();
        await CrearDisenoAsync(client, descripcion);

        var response = await client.PostAsJsonAsync(Ruta, new DisenoRequest(descripcion.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_DescripcionDeDisenoInactivo_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var descripcion = NuevaDescripcion();
        var creado = await CrearDisenoAsync(client, descripcion);
        await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null);

        var response = await client.PostAsJsonAsync(Ruta, new DisenoRequest(descripcion.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConDescripcionVacia_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new DisenoRequest("   "));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConDescripcionDemasiadoLarga_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new DisenoRequest(new string('A', 46)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaSinFiltroYTodosPorEstado()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var activo = await CrearDisenoAsync(client, NuevaDescripcion());
        var inactivo = await CrearDisenoAsync(client, NuevaDescripcion());
        await client.PatchAsync($"{Ruta}/{inactivo.Id}/desactivar", null);

        var todos = await client.GetFromJsonAsync<List<DisenoResponse>>(Ruta);
        Assert.Contains(todos!, d => d.Id == activo.Id);
        Assert.Contains(todos!, d => d.Id == inactivo.Id);

        var activos = await client.GetFromJsonAsync<List<DisenoResponse>>($"{Ruta}?activo=true");
        Assert.Contains(activos!, d => d.Id == activo.Id);
        Assert.DoesNotContain(activos!, d => d.Id == inactivo.Id);

        var inactivos = await client.GetFromJsonAsync<List<DisenoResponse>>($"{Ruta}?activo=false");
        Assert.Contains(inactivos!, d => d.Id == inactivo.Id);
        Assert.DoesNotContain(inactivos!, d => d.Id == activo.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.GetAsync($"{Ruta}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EditaDisenoSinCambiarEstadoNiFecha()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creado = await CrearDisenoAsync(client, NuevaDescripcion());
        await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null);
        var inicial = await client.GetFromJsonAsync<DisenoResponse>($"{Ruta}/{creado.Id}");
        var nueva = NuevaDescripcion();

        var response = await client.PutAsJsonAsync($"{Ruta}/{creado.Id}", new DisenoRequest(nueva));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<DisenoResponse>();
        Assert.Equal(nueva, editado!.Descripcion);
        Assert.False(editado.Activo);
        Assert.Equal(inicial!.FechaCreacion, editado.FechaCreacion);
    }

    [PostgresFact]
    public async Task Put_Inexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PutAsJsonAsync($"{Ruta}/99999999", new DisenoRequest("X"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_DescripcionDuplicada_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var primero = await CrearDisenoAsync(client, NuevaDescripcion());
        var segundo = await CrearDisenoAsync(client, NuevaDescripcion());

        var response = await client.PutAsJsonAsync($"{Ruta}/{segundo.Id}", new DisenoRequest(primero.Descripcion.ToLowerInvariant()));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaIdempotentePreservandoFecha()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var creado = await CrearDisenoAsync(client, NuevaDescripcion());
        var inicial = await client.GetFromJsonAsync<DisenoResponse>($"{Ruta}/{creado.Id}");

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/desactivar", null)).StatusCode);
        var desactivado = await client.GetFromJsonAsync<DisenoResponse>($"{Ruta}/{creado.Id}");
        Assert.False(desactivado!.Activo);
        Assert.Equal(inicial!.FechaCreacion, desactivado.FechaCreacion);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<DisenoResponse>($"{Ruta}/{creado.Id}"))!.Activo);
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

    [PostgresFact]
    public async Task UnicidadCaseInsensitive_EstaEnPostgres()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var descripcion = NuevaDescripcion();
        await CrearDisenoAsync(client, descripcion);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.DisenosMontura.Add(DisenoMontura.Crear(descripcion.ToLowerInvariant(), DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
