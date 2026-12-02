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
public class ProveedorEndpointsTests
{
    private static long _contadorRuc = 13000000000;

    private readonly PostgresApiFixture _fixture;

    public ProveedorEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private sealed record OrganizacionRequest(string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record CrearProveedorRequest(string Ruc, string RazonSocial, string? NombreComercial, string? Direccion, string? Telefono, string? Celular, string? Email);

    private sealed record ProveedorResponse(
        int Id, string Ruc, string RazonSocial, string? NombreComercial, string? Direccion,
        string? Telefono, string? Celular, string? Email, bool Activo, DateTimeOffset FechaCreacion, bool? AsociacionActiva);

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private static async Task<int> CrearOrganizacionAsync(HttpClient client)
    {
        var response = await client.PostAsJsonAsync(
            "/api/platform/organizaciones",
            new OrganizacionRequest(NuevoRuc(), "Óptica Central S.A.C.", "Av. Siempre Viva 123", null, null));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<OrganizacionIdResponse>())!.Id;
    }

    private static string Ruta(int organizacionId) => $"/api/organizaciones/{organizacionId}/proveedores";

    private Task<HttpClient> CrearClienteHttpOrganizacionAsync(int organizacionId)
    {
        var token = _fixture.CrearTokenOrganizacion(organizacionId);
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Task.FromResult(client);
    }

    private static CrearProveedorRequest Solicitud(string? ruc = null)
        => new(ruc ?? NuevoRuc(), "GRUPO OPTICO S.A.C.", "OPTICA VISIÓN", "Av. Grau 123", null, null, "prov@optica.test");

    [PostgresFact]
    public async Task Post_RucInexistente_CreaProveedorYAsociacion()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var ruc = NuevoRuc();

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud(ruc));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<ProveedorResponse>();
        Assert.NotNull(creado);
        Assert.Equal(ruc, creado!.Ruc);
        Assert.True(creado.Activo);
        Assert.True(creado.AsociacionActiva == true);

        var obtenido = await client.GetFromJsonAsync<ProveedorResponse>($"{Ruta(organizacionId)}/{creado.Id}");
        Assert.Equal(ruc, obtenido!.Ruc);
    }

    [PostgresFact]
    public async Task Post_MismoRucEnOtraOrganizacion_ReutilizaElProveedor()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var clientB = await CrearClienteHttpOrganizacionAsync(organizacionB);
        var ruc = NuevoRuc();
        var primero = await (await clientA.PostAsJsonAsync(Ruta(organizacionA), Solicitud(ruc)))
            .Content.ReadFromJsonAsync<ProveedorResponse>();

        var segundo = await (await clientB.PostAsJsonAsync(Ruta(organizacionB), Solicitud(ruc)))
            .Content.ReadFromJsonAsync<ProveedorResponse>();

        Assert.Equal(primero!.Id, segundo!.Id);
    }

    [PostgresFact]
    public async Task Post_AsociacionDuplicada_NoCreaOtraFila()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var ruc = NuevoRuc();
        await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud(ruc));
        await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud(ruc));

        var listado = await client.GetFromJsonAsync<List<ProveedorResponse>>(Ruta(organizacionId));
        Assert.Single(listado!);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorEstadoDeAsociacion()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var primero = await (await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud())).Content.ReadFromJsonAsync<ProveedorResponse>();
        var segundo = await (await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud())).Content.ReadFromJsonAsync<ProveedorResponse>();
        await client.PatchAsync($"{Ruta(organizacionId)}/{segundo!.Id}/desactivar", null);

        var activas = await client.GetFromJsonAsync<List<ProveedorResponse>>($"{Ruta(organizacionId)}?activo=true");
        Assert.Contains(activas!, p => p.Id == primero!.Id);
        Assert.DoesNotContain(activas!, p => p.Id == segundo.Id);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactivaAsociacion()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creado = await (await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud())).Content.ReadFromJsonAsync<ProveedorResponse>();

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta(organizacionId)}/{creado!.Id}/desactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<ProveedorResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.AsociacionActiva == false);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PatchAsync($"{Ruta(organizacionId)}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<ProveedorResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.AsociacionActiva == true);
    }

    [PostgresFact]
    public async Task Get_ProveedorNoAsociado_Devuelve404()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var clientB = await CrearClienteHttpOrganizacionAsync(organizacionB);
        var creado = await (await clientA.PostAsJsonAsync(Ruta(organizacionA), Solicitud())).Content.ReadFromJsonAsync<ProveedorResponse>();

        var response = await clientB.GetAsync($"{Ruta(organizacionB)}/{creado!.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_EdicionGlobal_ActualizaDatosMaestros()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creado = await (await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud())).Content.ReadFromJsonAsync<ProveedorResponse>();

        var response = await plataforma.PutAsJsonAsync(
            $"/api/platform/proveedores/{creado!.Id}",
            new CrearProveedorRequest(creado.Ruc, "NUEVA RAZÓN SOCIAL", null, null, null, null, null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<ProveedorResponse>();
        Assert.Equal("NUEVA RAZÓN SOCIAL", editado!.RazonSocial);
    }

    [PostgresFact]
    public async Task Patch_DesactivacionGlobal_CambiaEstadoGlobal()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creado = await (await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud())).Content.ReadFromJsonAsync<ProveedorResponse>();

        var desactivar = await plataforma.PatchAsync($"/api/platform/proveedores/{creado!.Id}/desactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var reactivar = await plataforma.PatchAsync($"/api/platform/proveedores/{creado.Id}/reactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, reactivar.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConRucInvalido_Devuelve400()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud("123"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConOrganizacionInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpOrganizacionAsync(99999999);

        var response = await client.PostAsJsonAsync(Ruta(99999999), Solicitud());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync(Ruta(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenInvalido_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

        var response = await client.GetAsync(Ruta(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenExpirado_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenExpirado(_fixture.UsuarioActivoId));

        var response = await client.GetAsync(Ruta(1));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task UnicidadGlobal_DeRuc_EstaEnPostgres()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ruc = NuevoRuc();

        db.Proveedores.Add(Proveedor.Crear(ruc, "RAZÓN A", null, null, null, null, null, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();

        db.Proveedores.Add(Proveedor.Crear(ruc, "RAZÓN B", null, null, null, null, null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task UnicidadDeAsociacion_EstaEnPostgres()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creado = await (await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud())).Content.ReadFromJsonAsync<ProveedorResponse>();

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.OrganizacionProveedores.Add(OrganizacionProveedor.Crear(organizacionId, creado!.Id, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
