using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Optica.Api.Security;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class OrganizacionAuthEndpointsTests
{
    private static long _contadorRuc = 81000000000;
    private static long _contadorUsuario = 31000000;

    private readonly PostgresApiFixture _fixture;

    public OrganizacionAuthEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoUsuario() => $"org-user-{Interlocked.Increment(ref _contadorUsuario)}";

    private sealed record LoginRequest(string Username, string Password);

    private sealed record LoginResponse(string AccessToken, int ExpiresIn);

    private sealed record ErrorResponse(string Message);

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record CrearUsuarioRequest(string Username, string Email, string Password, string Nombre);

    private sealed record UsuarioResponse(
        int Id, int OrganizacionId, string Username, string Email, string Nombre, bool Activo, DateTimeOffset FechaCreacion);

    private sealed record TiendaRequest(string Nombre, string Direccion, string? Telefono, string? Celular);

    private sealed record TiendaIdResponse(int Id);

    private sealed record AsignarTiendaRequest(int TiendaId);

    private async Task<HttpClient> CrearClientePlataformaAsync()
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
            new OrganizacionRequest(NuevoRuc(), "Óptica de Prueba S.A.C.", "Av. Prueba 123", null, null));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<OrganizacionIdResponse>())!.Id;
    }

    private async Task<(int OrganizacionId, int UsuarioId, int TiendaId)> CrearUsuarioAsync(
        string username, string password, bool activo = true, bool conTienda = true)
    {
        var client = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(client);

        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/usuarios",
            new CrearUsuarioRequest(username, $"{username}@optica.test", password, "Usuario"));
        response.EnsureSuccessStatusCode();

        var creado = await response.Content.ReadFromJsonAsync<UsuarioResponse>();

        var tiendaId = 0;

        if (conTienda)
        {
            tiendaId = await CrearTiendaAsync(organizacionId, $"Tienda {username}");
            await AsignarTiendaAsync(organizacionId, creado!.Id, tiendaId);
        }

        if (!activo)
        {
            await client.PatchAsync(
                $"/api/organizaciones/{organizacionId}/usuarios/{creado!.Id}/desactivar", null);
        }

        return (organizacionId, creado!.Id, tiendaId);
    }

    private HttpClient CrearClienteOrganizacion(int organizacionId)
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenOrganizacion(organizacionId));
        return client;
    }

    private async Task<int> CrearTiendaAsync(int organizacionId, string nombre)
    {
        var client = CrearClienteOrganizacion(organizacionId);
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/tiendas",
            new TiendaRequest(nombre, "Dirección", null, null));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<TiendaIdResponse>())!.Id;
    }

    private async Task AsignarTiendaAsync(int organizacionId, int usuarioId, int tiendaId)
    {
        var client = CrearClienteOrganizacion(organizacionId);
        var response = await client.PostAsJsonAsync(
            $"/api/usuarios/{usuarioId}/tiendas",
            new AsignarTiendaRequest(tiendaId));
        response.EnsureSuccessStatusCode();
    }

    private async Task DesactivarTiendaAsync(int organizacionId, int tiendaId)
    {
        var client = CrearClienteOrganizacion(organizacionId);
        var response = await client.PatchAsync(
            $"/api/organizaciones/{organizacionId}/tiendas/{tiendaId}/desactivar", null);
        response.EnsureSuccessStatusCode();
    }

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password)
    {
        return client.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, password));
    }

    [PostgresFact]
    public async Task Login_ConCredencialesValidas_DevuelveJwtDeOrganizacion()
    {
        var username = NuevoUsuario();
        var (organizacionId, usuarioId, tiendaId) = await CrearUsuarioAsync(username, "Secret123!");
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, username, "Secret123!");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
        Assert.True(body.ExpiresIn > 0);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(body.AccessToken);
        Assert.Equal(usuarioId.ToString(), jwt.Claims.Single(c => c.Type == "sub").Value);
        Assert.Equal(organizacionId.ToString(), jwt.Claims.Single(c => c.Type == "organizacion_id").Value);
        Assert.Equal(tiendaId.ToString(), jwt.Claims.Single(c => c.Type == "tienda_id").Value);
        Assert.Equal("organizacion", jwt.Claims.Single(c => c.Type == "scope").Value);
        Assert.Equal(PostgresApiFixture.Issuer, jwt.Issuer);
        Assert.Contains(PostgresApiFixture.Audience, jwt.Audiences);
        Assert.True(jwt.ValidTo > DateTime.UtcNow);

        var crudo = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", crudo, StringComparison.OrdinalIgnoreCase);
    }

    [PostgresFact]
    public async Task Login_SinTiendasAsignadas_Devuelve403ConCodigo()
    {
        var username = NuevoUsuario();
        await CrearUsuarioAsync(username, "Secret123!", conTienda: false);
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, username, "Secret123!");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        var crudo = await response.Content.ReadAsStringAsync();
        using var documento = JsonDocument.Parse(crudo);
        Assert.Equal("tienda_no_asignada", documento.RootElement.GetProperty("code").GetString());
        Assert.False(documento.RootElement.TryGetProperty("accessToken", out _));
    }

    [PostgresFact]
    public async Task Login_ConSoloTiendasInactivas_Devuelve403()
    {
        var username = NuevoUsuario();
        var (organizacionId, _, tiendaId) = await CrearUsuarioAsync(username, "Secret123!");
        await DesactivarTiendaAsync(organizacionId, tiendaId);
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, username, "Secret123!");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Login_ConVariasTiendas_SeleccionaLaDeMenorId()
    {
        var username = NuevoUsuario();
        var (organizacionId, usuarioId, primera) = await CrearUsuarioAsync(username, "Secret123!");
        var segunda = await CrearTiendaAsync(organizacionId, $"Tienda extra {username}");
        await AsignarTiendaAsync(organizacionId, usuarioId, segunda);
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, username, "Secret123!");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(body!.AccessToken);
        Assert.Equal(primera.ToString(), jwt.Claims.Single(c => c.Type == "tienda_id").Value);
    }

    [PostgresFact]
    public async Task Login_ConPasswordIncorrecta_Devuelve401Generico()
    {
        var username = NuevoUsuario();
        await CrearUsuarioAsync(username, "Secret123!", conTienda: false);
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, username, "incorrecta");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("Credenciales inválidas.", body!.Message);
    }

    [PostgresFact]
    public async Task Login_ConUsernameInexistente_Devuelve401Generico()
    {
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, NuevoUsuario(), "Secret123!");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("Credenciales inválidas.", body!.Message);
    }

    [PostgresFact]
    public async Task Login_ConUsuarioInactivo_Devuelve401Generico()
    {
        var username = NuevoUsuario();
        await CrearUsuarioAsync(username, "Secret123!", activo: false, conTienda: false);
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, username, "Secret123!");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task Login_ConOrganizacionInactiva_Devuelve401Generico()
    {
        var username = NuevoUsuario();
        var (organizacionId, _, _) = await CrearUsuarioAsync(username, "Secret123!", conTienda: false);
        var plataforma = await CrearClientePlataformaAsync();
        await plataforma.PatchAsync($"/api/platform/organizaciones/{organizacionId}/desactivar", null);
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, username, "Secret123!");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task Login_NoRevelaSiElUsuarioExiste()
    {
        var username = NuevoUsuario();
        await CrearUsuarioAsync(username, "Secret123!", conTienda: false);
        var client = _fixture.CreateClient();

        var inexistente = await LoginAsync(client, NuevoUsuario(), "Secret123!");
        var incorrecta = await LoginAsync(client, username, "incorrecta");

        Assert.Equal(HttpStatusCode.Unauthorized, inexistente.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, incorrecta.StatusCode);
        Assert.Equal(
            await inexistente.Content.ReadAsStringAsync(),
            await incorrecta.Content.ReadAsStringAsync());
    }

    [PostgresFact]
    public async Task LoginDePlataforma_MantieneSusClaimsActuales()
    {
        var client = _fixture.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/platform/auth/login",
            new LoginRequest(PostgresApiFixture.UsernameActivo, PostgresApiFixture.Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(body!.AccessToken);

        Assert.Equal(_fixture.UsuarioActivoId.ToString(), jwt.Claims.Single(c => c.Type == "sub").Value);
        Assert.Equal("platform", jwt.Claims.Single(c => c.Type == "scope").Value);
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "organizacion_id");
        Assert.DoesNotContain(jwt.Claims, c => c.Type == "tienda_id");
    }

    [PostgresFact]
    public async Task TokenExpirado_EsRechazadoEnEndpointProtegido()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenExpirado(_fixture.UsuarioActivoId));

        var response = await client.GetAsync("/api/platform/organizaciones");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<string> ObtenerTokenOrganizacionAsync(string username, string password)
    {
        var client = _fixture.CreateClient();
        var response = await LoginAsync(client, username, password);
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return body!.AccessToken;
    }

    [PostgresFact]
    public async Task TokenDeOrganizacion_AccedeASuPropiaOrganizacion()
    {
        var username = NuevoUsuario();
        var (organizacionId, _, _) = await CrearUsuarioAsync(username, "Secret123!");
        var token = await ObtenerTokenOrganizacionAsync(username, "Secret123!");

        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync($"/api/organizaciones/{organizacionId}/clientes");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenDeOrganizacion_NoAccedeAOtraOrganizacion()
    {
        var username = NuevoUsuario();
        await CrearUsuarioAsync(username, "Secret123!");
        var token = await ObtenerTokenOrganizacionAsync(username, "Secret123!");
        var plataforma = await CrearClientePlataformaAsync();
        var otraOrganizacion = await CrearOrganizacionAsync(plataforma);

        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync($"/api/organizaciones/{otraOrganizacion}/clientes");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task EndpointDeOrganizacion_SinTiendaId_SigueFuncionando()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenOrganizacion(organizacionId));

        var response = await client.GetAsync($"/api/organizaciones/{organizacionId}/clientes");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenDePlataforma_NoAccedeAEndpointDeOrganizacion()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);

        var response = await plataforma.GetAsync($"/api/organizaciones/{organizacionId}/clientes");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task TokenDeOrganizacion_NoAccedeAEndpointDePlataforma()
    {
        var username = NuevoUsuario();
        await CrearUsuarioAsync(username, "Secret123!");
        var token = await ObtenerTokenOrganizacionAsync(username, "Secret123!");

        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var response = await client.GetAsync("/api/platform/organizaciones");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public void Contexto_RecuperaLosIdentificadoresDesdeLosClaims()
    {
        var claims = new[]
        {
            new Claim("sub", "42"),
            new Claim("organizacion_id", "7"),
            new Claim("tienda_id", "9"),
            new Claim("scope", "organizacion")
        };
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"))
        };
        var contexto = new HttpUsuarioContext(new HttpContextAccessor { HttpContext = http });

        Assert.Equal(42, contexto.UsuarioId);
        Assert.Equal(7, contexto.OrganizacionId);
        Assert.Equal(9, contexto.TiendaId);
        Assert.Equal("organizacion", contexto.Scope);
    }

    [Fact]
    public void Contexto_SinClaims_DevuelveValoresNulos()
    {
        var http = new DefaultHttpContext();
        var contexto = new HttpUsuarioContext(new HttpContextAccessor { HttpContext = http });

        Assert.Null(contexto.UsuarioId);
        Assert.Null(contexto.OrganizacionId);
        Assert.Null(contexto.TiendaId);
        Assert.Null(contexto.Scope);
    }
}
