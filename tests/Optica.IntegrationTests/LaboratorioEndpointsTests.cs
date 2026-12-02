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
public class LaboratorioEndpointsTests
{
    private static long _contadorRuc = 14000000000;

    private readonly PostgresApiFixture _fixture;

    public LaboratorioEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private sealed record CrearLaboratorioRequest(int ProveedorId);

    private sealed record LaboratorioResponse(
        int Id, int ProveedorId, string RazonSocial, string Ruc, string? NombreComercial, bool Activo, DateTimeOffset FechaCreacion);

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private async Task<int> SembrarProveedorAsync(bool activo = true)
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var proveedor = Proveedor.Crear(NuevoRuc(), $"PROVEEDOR {NuevoRuc()}", null, null, null, null, null, DateTimeOffset.UtcNow);

        if (!activo)
        {
            proveedor.Desactivar();
        }

        db.Proveedores.Add(proveedor);
        await db.SaveChangesAsync();
        return proveedor.Id;
    }

    private const string Ruta = "/api/laboratorios";

    [PostgresFact]
    public async Task Post_ConProveedorExistenteActivo_CreaLaboratorio()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var proveedorId = await SembrarProveedorAsync();

        var response = await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(proveedorId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<LaboratorioResponse>();
        Assert.NotNull(creado);
        Assert.Equal(proveedorId, creado!.ProveedorId);
        Assert.True(creado.Activo);
        Assert.False(string.IsNullOrWhiteSpace(creado.RazonSocial));

        var obtenido = await client.GetFromJsonAsync<LaboratorioResponse>($"{Ruta}/{creado.Id}");
        Assert.Equal(proveedorId, obtenido!.ProveedorId);
    }

    [PostgresFact]
    public async Task Post_ConProveedorInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(99999999));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConProveedorInactivo_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var proveedorId = await SembrarProveedorAsync(activo: false);

        var response = await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(proveedorId));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ProveedorYaRegistrado_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var proveedorId = await SembrarProveedorAsync();
        await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(proveedorId));

        var response = await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(proveedorId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorEstado()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var proveedorA = await SembrarProveedorAsync();
        var proveedorB = await SembrarProveedorAsync();
        var activo = await (await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(proveedorA))).Content.ReadFromJsonAsync<LaboratorioResponse>();
        var aDesactivar = await (await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(proveedorB))).Content.ReadFromJsonAsync<LaboratorioResponse>();
        await client.PatchAsync($"{Ruta}/{aDesactivar!.Id}/desactivar", null);

        var activos = await client.GetFromJsonAsync<List<LaboratorioResponse>>($"{Ruta}?activo=true");
        Assert.Contains(activos!, l => l.Id == activo!.Id);
        Assert.DoesNotContain(activos!, l => l.Id == aDesactivar.Id);

        var inactivos = await client.GetFromJsonAsync<List<LaboratorioResponse>>($"{Ruta}?activo=false");
        Assert.Contains(inactivos!, l => l.Id == aDesactivar.Id);
    }

    [PostgresFact]
    public async Task Get_PorIdInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();

        var response = await client.GetAsync($"{Ruta}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var proveedorId = await SembrarProveedorAsync();
        var creado = await (await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(proveedorId))).Content.ReadFromJsonAsync<LaboratorioResponse>();

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado!.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<LaboratorioResponse>($"{Ruta}/{creado.Id}"))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<LaboratorioResponse>($"{Ruta}/{creado.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task Patch_ReactivarConProveedorInactivo_Devuelve400()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var proveedorId = await SembrarProveedorAsync();
        var creado = await (await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(proveedorId))).Content.ReadFromJsonAsync<LaboratorioResponse>();
        await client.PatchAsync($"{Ruta}/{creado!.Id}/desactivar", null);

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var proveedor = await db.Proveedores.SingleAsync(p => p.Id == proveedorId);
            proveedor.Desactivar();
            await db.SaveChangesAsync();
        }

        var response = await client.PatchAsync($"{Ruta}/{creado.Id}/reactivar", null);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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
    public async Task UnicidadDeProveedorId_EstaEnPostgres()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var proveedorId = await SembrarProveedorAsync();
        await client.PostAsJsonAsync(Ruta, new CrearLaboratorioRequest(proveedorId));

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Laboratorios.Add(Laboratorio.Crear(proveedorId, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task ForeignKey_ProveedorInexistente_FallaEnPostgres()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Laboratorios.Add(Laboratorio.Crear(99999999, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
