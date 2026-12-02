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
public class EmpresaFiscalEndpointsTests
{
    private static long _contadorRuc = 60000000000;

    private readonly PostgresApiFixture _fixture;

    public EmpresaFiscalEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record EmpresaFiscalRequest(
        string Ruc, string RazonSocial, string? NombreComercial, string DireccionFiscal, string? Telefono);

    private sealed record EmpresaFiscalResponse(
        int Id, int OrganizacionId, string Ruc, string RazonSocial, string? NombreComercial,
        string DireccionFiscal, string? Telefono, bool Activo, DateTimeOffset FechaCreacion);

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

        var creada = await response.Content.ReadFromJsonAsync<OrganizacionIdResponse>();
        return creada!.Id;
    }

    private Task<HttpClient> CrearClienteHttpOrganizacionAsync(int organizacionId)
    {
        var token = _fixture.CrearTokenOrganizacion(organizacionId);
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Task.FromResult(client);
    }

    private static string Ruta(int organizacionId) => $"/api/organizaciones/{organizacionId}/empresa-fiscal";

    private static EmpresaFiscalRequest Solicitud(string? ruc = null)
    {
        return new EmpresaFiscalRequest(
            ruc ?? NuevoRuc(), "GRUPO OPTICO S.A.C.", "OPTICA BUENA VISION", "Av. Grau 123", "073300000");
    }

    [PostgresFact]
    public async Task Post_CreaEmpresaFiscalYPersisteEnPostgres()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var ruc = NuevoRuc();

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud(ruc));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var creada = await response.Content.ReadFromJsonAsync<EmpresaFiscalResponse>();
        Assert.NotNull(creada);
        Assert.Equal(organizacionId, creada!.OrganizacionId);
        Assert.Equal(ruc, creada.Ruc);
        Assert.True(creada.Activo);

        var obtenida = await client.GetFromJsonAsync<EmpresaFiscalResponse>(Ruta(organizacionId));
        Assert.NotNull(obtenida);
        Assert.Equal(ruc, obtenida!.Ruc);
    }

    [PostgresFact]
    public async Task Put_EditaEmpresaFiscal()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud());

        var response = await client.PutAsJsonAsync(Ruta(organizacionId), new EmpresaFiscalRequest(
            NuevoRuc(), "NUEVA RAZON", null, "Nueva Dirección", null));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editada = await response.Content.ReadFromJsonAsync<EmpresaFiscalResponse>();
        Assert.Equal("NUEVA RAZON", editada!.RazonSocial);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud());

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<EmpresaFiscalResponse>(Ruta(organizacionId)))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<EmpresaFiscalResponse>(Ruta(organizacionId)))!.Activo);
    }

    [PostgresFact]
    public async Task Post_SegundaEmpresaFiscalParaLaOrganizacion_Devuelve409()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud());

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud());

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_RucDuplicadoEnOtraOrganizacion_Devuelve409()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var clientB = await CrearClienteHttpOrganizacionAsync(organizacionB);
        var ruc = NuevoRuc();
        await clientA.PostAsJsonAsync(Ruta(organizacionA), Solicitud(ruc));

        var response = await clientB.PostAsJsonAsync(Ruta(organizacionB), Solicitud(ruc));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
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
    public async Task Get_CuandoLaOrganizacionNoTieneEmpresaFiscal_Devuelve404()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        var response = await client.GetAsync(Ruta(organizacionId));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_EmpresaFiscalDeOtraOrganizacion_Devuelve403()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        await clientA.PostAsJsonAsync(Ruta(organizacionA), Solicitud());

        var response = await clientA.GetAsync(Ruta(organizacionB));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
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
    public async Task ForeignKey_OrganizacionInexistente_FallaEnPostgres()
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.EmpresasFiscales.Add(EmpresaFiscal.Crear(
            99999999, NuevoRuc(), "RAZON", null, "Dirección", null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task Restriccion_UnaEmpresaFiscalPorOrganizacion_EstaEnPostgres()
    {
        int organizacionId;

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var organizacion = Organizacion.Crear(
                NuevoRuc(), "Óptica", "Dirección", null, null, DateTimeOffset.UtcNow);
            db.Organizaciones.Add(organizacion);
            await db.SaveChangesAsync();
            organizacionId = organizacion.Id;

            db.EmpresasFiscales.Add(EmpresaFiscal.Crear(
                organizacionId, NuevoRuc(), "RAZON", null, "Dirección", null, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
        }

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.EmpresasFiscales.Add(EmpresaFiscal.Crear(
                organizacionId, NuevoRuc(), "RAZON 2", null, "Dirección", null, DateTimeOffset.UtcNow));

            await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        }
    }
}
