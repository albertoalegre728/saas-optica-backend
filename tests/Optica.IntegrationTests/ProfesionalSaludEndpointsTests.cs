using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Infrastructure.Persistence;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class ProfesionalSaludEndpointsTests
{
    private static long _contadorRuc = 12000000000;
    private static long _contadorDni = 70000000;

    private readonly PostgresApiFixture _fixture;

    public ProfesionalSaludEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoDni() => (Interlocked.Increment(ref _contadorDni) % 100000000).ToString("D8");

    private sealed record OrganizacionRequest(string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record CrearTrabajadorRequest(
        string? TipoDocumento, string NumeroDocumento, string Nombres, string ApellidoPaterno, string ApellidoMaterno,
        DateOnly? FechaNacimiento, string? Direccion, string? Telefono, string? Celular, string? Email,
        string Cargo, string? Sexo, DateOnly? FechaIngreso);

    private sealed record IdResponse(int Id);

    private sealed record CrearProfesionalRequest(int TrabajadorId);

    private sealed record ProfesionalResponse(
        int Id, int OrganizacionId, int TrabajadorId, bool Activo, DateTimeOffset FechaCreacion);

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

    private Task<HttpClient> CrearClienteHttpOrganizacionAsync(int organizacionId)
    {
        var token = _fixture.CrearTokenOrganizacion(organizacionId);
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Task.FromResult(client);
    }

    private static async Task<int> CrearTrabajadorAsync(HttpClient client, int organizacionId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/trabajadores",
            new CrearTrabajadorRequest("DNI", NuevoDni(), "Juan", "Pérez", "Gómez", null, null, null, null, null,
                "Optómetra", null, new DateOnly(2024, 1, 15)));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private static string Ruta(int organizacionId) => $"/api/organizaciones/{organizacionId}/profesionales-salud";

    [PostgresFact]
    public async Task Post_RegistraProfesionalYPersiste()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), new CrearProfesionalRequest(trabajadorId));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<ProfesionalResponse>();
        Assert.NotNull(creado);
        Assert.Equal(organizacionId, creado!.OrganizacionId);
        Assert.Equal(trabajadorId, creado.TrabajadorId);
        Assert.True(creado.Activo);

        var obtenido = await client.GetFromJsonAsync<ProfesionalResponse>($"{Ruta(organizacionId)}/{creado.Id}");
        Assert.Equal(trabajadorId, obtenido!.TrabajadorId);
    }

    [PostgresFact]
    public async Task Post_TrabajadorYaRegistrado_Devuelve409()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        await client.PostAsJsonAsync(Ruta(organizacionId), new CrearProfesionalRequest(trabajadorId));

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), new CrearProfesionalRequest(trabajadorId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConTrabajadorDeOtraOrganizacion_Devuelve404()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var clientB = await CrearClienteHttpOrganizacionAsync(organizacionB);
        var trabajadorB = await CrearTrabajadorAsync(clientB, organizacionB);

        var response = await clientA.PostAsJsonAsync(Ruta(organizacionA), new CrearProfesionalRequest(trabajadorB));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaFiltrandoInactivos()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorA = await CrearTrabajadorAsync(client, organizacionId);
        var trabajadorB = await CrearTrabajadorAsync(client, organizacionId);
        await client.PostAsJsonAsync(Ruta(organizacionId), new CrearProfesionalRequest(trabajadorA));
        var segundo = await client.PostAsJsonAsync(Ruta(organizacionId), new CrearProfesionalRequest(trabajadorB));
        var segundoDto = await segundo.Content.ReadFromJsonAsync<ProfesionalResponse>();
        await client.PatchAsync($"{Ruta(organizacionId)}/{segundoDto!.Id}/desactivar", null);

        var activos = await client.GetFromJsonAsync<List<ProfesionalResponse>>(Ruta(organizacionId));
        var todos = await client.GetFromJsonAsync<List<ProfesionalResponse>>($"{Ruta(organizacionId)}?incluirInactivos=true");

        Assert.Single(activos!);
        Assert.Equal(2, todos!.Count);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        var response = await client.PostAsJsonAsync(Ruta(organizacionId), new CrearProfesionalRequest(trabajadorId));
        var creado = await response.Content.ReadFromJsonAsync<ProfesionalResponse>();

        var desactivar = await client.PatchAsync($"{Ruta(organizacionId)}/{creado!.Id}/desactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);
        Assert.False((await client.GetFromJsonAsync<ProfesionalResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.Activo);

        var reactivar = await client.PatchAsync($"{Ruta(organizacionId)}/{creado.Id}/reactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, reactivar.StatusCode);
        Assert.True((await client.GetFromJsonAsync<ProfesionalResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task Get_ProfesionalDeOtraOrganizacion_Devuelve403()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var trabajadorA = await CrearTrabajadorAsync(clientA, organizacionA);
        var response = await clientA.PostAsJsonAsync(Ruta(organizacionA), new CrearProfesionalRequest(trabajadorA));
        var creado = await response.Content.ReadFromJsonAsync<ProfesionalResponse>();

        var otra = await clientA.GetAsync($"{Ruta(organizacionB)}/{creado!.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, otra.StatusCode);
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
    public async Task ForeignKeyCompuesta_ImpideTrabajadorDeOtraOrganizacion()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientB = await CrearClienteHttpOrganizacionAsync(organizacionB);
        var trabajadorB = await CrearTrabajadorAsync(clientB, organizacionB);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.ProfesionalesSalud.Add(ProfesionalSalud.Crear(organizacionA, trabajadorB, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task RestriccionUnica_ImpideDuplicarTrabajadorEnLaOrganizacion()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        await client.PostAsJsonAsync(Ruta(organizacionId), new CrearProfesionalRequest(trabajadorId));

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.ProfesionalesSalud.Add(ProfesionalSalud.Crear(organizacionId, trabajadorId, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
