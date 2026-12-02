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
public class ClienteEndpointsTests
{
    private static long _contadorRuc = 40000000000;
    private static long _contadorDni = 20000000;

    private readonly PostgresApiFixture _fixture;

    public ClienteEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoDni() => (Interlocked.Increment(ref _contadorDni) % 100000000).ToString("D8");

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record ClienteRequest(
        string? TipoCliente, string? TipoDocumento, string NumeroDocumento,
        string? Nombres, string? ApellidoPaterno, string? ApellidoMaterno,
        DateOnly? FechaNacimiento, int? OcupacionId, string? Sexo, string? RazonSocial,
        string? Direccion, string? Telefono, string? Celular, string? Email);

    private sealed record ClienteResponse(
        int Id, int OrganizacionId, string? TipoCliente, string? TipoDocumento, string NumeroDocumento,
        string? Nombres, string? ApellidoPaterno, string? ApellidoMaterno, DateOnly? FechaNacimiento,
        int? OcupacionId, string? Sexo, string? RazonSocial, string? Direccion, string? Telefono,
        string? Celular, string? Email, bool Activo, DateTimeOffset FechaCreacion);

    private static ClienteRequest Natural(string? dni = null)
    {
        return new ClienteRequest(
            "PERSONA_NATURAL", "DNI", dni ?? NuevoDni(),
            "Juan", "Pérez", "Gómez", null, null, null, null,
            "Av. Siempre Viva 123", "014567890", "987654321", "juan@optica.test");
    }

    private static ClienteRequest Juridica(string? ruc = null)
    {
        return new ClienteRequest(
            "PERSONA_JURIDICA", "RUC", ruc ?? NuevoRuc(),
            null, null, null, null, null, null, "Óptica Central S.A.C.",
            null, null, null, null);
    }

    private async Task<HttpClient> CrearClienteHttpAutenticadoAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private Task<HttpClient> CrearClienteHttpOrganizacionAsync(int organizacionId)
    {
        var token = _fixture.CrearTokenOrganizacion(organizacionId);
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return Task.FromResult(client);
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

    private static string Ruta(int organizacionId) => $"/api/organizaciones/{organizacionId}/clientes";

    private static async Task<ClienteResponse> CrearClienteAsync(
        HttpClient client, int organizacionId, ClienteRequest solicitud)
    {
        var response = await client.PostAsJsonAsync(Ruta(organizacionId), solicitud);
        response.EnsureSuccessStatusCode();

        var creado = await response.Content.ReadFromJsonAsync<ClienteResponse>();
        return creado!;
    }

    [PostgresFact]
    public async Task Post_PersonaNatural_YPersisteEnPostgres()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var dni = NuevoDni();

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Natural(dni));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var creado = await response.Content.ReadFromJsonAsync<ClienteResponse>();
        Assert.NotNull(creado);
        Assert.True(creado!.Id > 0);
        Assert.Equal(organizacionId, creado.OrganizacionId);
        Assert.Equal("PERSONA_NATURAL", creado.TipoCliente);
        Assert.Equal("DNI", creado.TipoDocumento);
        Assert.Equal(dni, creado.NumeroDocumento);
        Assert.True(creado.Activo);

        var obtenido = await client.GetFromJsonAsync<ClienteResponse>($"{Ruta(organizacionId)}/{creado.Id}");
        Assert.NotNull(obtenido);
        Assert.Equal(dni, obtenido!.NumeroDocumento);
    }

    [PostgresFact]
    public async Task Post_PersonaJuridica_EsValida()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        var creado = await CrearClienteAsync(client, organizacionId, Juridica());

        Assert.Equal("PERSONA_JURIDICA", creado.TipoCliente);
        Assert.Equal("Óptica Central S.A.C.", creado.RazonSocial);
        Assert.Null(creado.Nombres);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var activo = await CrearClienteAsync(client, organizacionId, Natural());
        var aDesactivar = await CrearClienteAsync(client, organizacionId, Natural());

        var desactivar = await client.PatchAsync($"{Ruta(organizacionId)}/{aDesactivar.Id}/desactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var activos = await client.GetFromJsonAsync<List<ClienteResponse>>($"{Ruta(organizacionId)}?activo=true");
        Assert.Contains(activos!, c => c.Id == activo.Id);
        Assert.DoesNotContain(activos!, c => c.Id == aDesactivar.Id);

        var inactivos = await client.GetFromJsonAsync<List<ClienteResponse>>($"{Ruta(organizacionId)}?activo=false");
        Assert.Contains(inactivos!, c => c.Id == aDesactivar.Id);
    }

    [PostgresFact]
    public async Task Put_EditaCliente()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creado = await CrearClienteAsync(client, organizacionId, Natural());

        var response = await client.PutAsJsonAsync($"{Ruta(organizacionId)}/{creado.Id}", new ClienteRequest(
            "PERSONA_NATURAL", "DNI", creado.NumeroDocumento,
            "María", "López", "Díaz", null, null, "FEMENINO", null,
            null, null, null, "maria@optica.test"));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<ClienteResponse>();
        Assert.Equal("María", editado!.Nombres);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creado = await CrearClienteAsync(client, organizacionId, Natural());

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/{creado.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<ClienteResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<ClienteResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task Post_DocumentoDuplicadoEnLaOrganizacion_Devuelve409()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var dni = NuevoDni();
        await CrearClienteAsync(client, organizacionId, Natural(dni));

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Natural(dni));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_MismoDocumentoEnOtrasOrganizaciones_EsPermitido()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var clientB = await CrearClienteHttpOrganizacionAsync(organizacionB);
        var dni = NuevoDni();
        await CrearClienteAsync(clientA, organizacionA, Natural(dni));

        var response = await clientB.PostAsJsonAsync(Ruta(organizacionB), Natural(dni));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConOrganizacionInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpOrganizacionAsync(99999999);

        var response = await client.PostAsJsonAsync(Ruta(99999999), Natural());

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ClienteInexistente_Devuelve404()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        var response = await client.GetAsync($"{Ruta(organizacionId)}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ClienteDeOtraOrganizacion_Devuelve403()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var cliente = await CrearClienteAsync(clientA, organizacionA, Natural());

        var response = await clientA.GetAsync($"{Ruta(organizacionB)}/{cliente.Id}");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConDniInvalido_Devuelve400()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Natural("123"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConRucInvalido_Devuelve400()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Juridica("2012345678"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConCombinacionInvalida_Devuelve400()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var combinacion = new ClienteRequest(
            "PERSONA_NATURAL", "RUC", NuevoRuc(),
            "Juan", "Pérez", "Gómez", null, null, null, null, null, null, null, null);

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), combinacion);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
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

        db.Clientes.Add(Cliente.Crear(
            99999999, Domain.Enums.TipoCliente.PERSONA_NATURAL, Domain.Enums.TipoDocumento.DNI,
            NuevoDni(), "Juan", "Pérez", "Gómez", null, null, null, null, null, null, null, null,
            DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task ForeignKey_OcupacionInexistente_FallaEnPostgres()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        db.Clientes.Add(Cliente.Crear(
            organizacionId, Domain.Enums.TipoCliente.PERSONA_NATURAL, Domain.Enums.TipoDocumento.DNI,
            NuevoDni(), "Juan", "Pérez", "Gómez", null, 99999999, null, null, null, null, null, null,
            DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
