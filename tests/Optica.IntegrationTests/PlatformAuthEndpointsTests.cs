using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class PlatformAuthEndpointsTests
{
    private readonly PostgresApiFixture _fixture;

    public PlatformAuthEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private sealed record LoginRequest(string Username, string Password);

    private sealed record LoginResponse(string AccessToken, int ExpiresIn);

    private sealed record ErrorResponse(string Message);

    private sealed record MeResponse(int Id, string Username, string Email, string Nombre, bool Activo);

    private static Task<HttpResponseMessage> LoginAsync(HttpClient client, string username, string password)
    {
        return client.PostAsJsonAsync("/api/platform/auth/login", new LoginRequest(username, password));
    }

    [PostgresFact]
    public async Task Login_ConCredencialesValidas_DevuelveJwtConClaimsDelUsuario()
    {
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, PostgresApiFixture.UsernameActivo, PostgresApiFixture.Password);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body!.AccessToken));
        Assert.True(body.ExpiresIn > 0);

        var jwt = new JwtSecurityTokenHandler().ReadJwtToken(body.AccessToken);
        Assert.Equal(_fixture.UsuarioActivoId.ToString(), jwt.Claims.First(c => c.Type == "sub").Value);
        Assert.Equal("platform", jwt.Claims.First(c => c.Type == "scope").Value);
        Assert.True(jwt.ValidTo > DateTime.UtcNow);
    }

    [PostgresFact]
    public async Task Login_ConUsernameInexistente_Devuelve401Generico()
    {
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, "no-existe", PostgresApiFixture.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("Credenciales inválidas.", body!.Message);
    }

    [PostgresFact]
    public async Task Login_ConPasswordIncorrecta_Devuelve401Generico()
    {
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, PostgresApiFixture.UsernameActivo, "incorrecta");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("Credenciales inválidas.", body!.Message);
    }

    [PostgresFact]
    public async Task Login_ConUsuarioInactivo_Devuelve401Generico()
    {
        var client = _fixture.CreateClient();

        var response = await LoginAsync(client, PostgresApiFixture.UsernameInactivo, PostgresApiFixture.Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        Assert.Equal("Credenciales inválidas.", body!.Message);
    }

    [PostgresFact]
    public async Task FalloDeLogin_NoRevelaSiElUsuarioExiste()
    {
        var client = _fixture.CreateClient();

        var inexistente = await LoginAsync(client, "no-existe", PostgresApiFixture.Password);
        var incorrecta = await LoginAsync(client, PostgresApiFixture.UsernameActivo, "incorrecta");
        var inactivo = await LoginAsync(client, PostgresApiFixture.UsernameInactivo, PostgresApiFixture.Password);

        var cuerpoInexistente = await inexistente.Content.ReadAsStringAsync();
        var cuerpoIncorrecta = await incorrecta.Content.ReadAsStringAsync();
        var cuerpoInactivo = await inactivo.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Unauthorized, inexistente.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, incorrecta.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, inactivo.StatusCode);
        Assert.Equal(cuerpoInexistente, cuerpoIncorrecta);
        Assert.Equal(cuerpoIncorrecta, cuerpoInactivo);
    }

    [PostgresFact]
    public async Task Me_SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.GetAsync("/api/platform/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task Me_ConTokenInvalido_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "abc.def.ghi");

        var response = await client.GetAsync("/api/platform/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task Me_ConTokenExpirado_Devuelve401()
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenExpirado(_fixture.UsuarioActivoId));

        var response = await client.GetAsync("/api/platform/auth/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task Me_ConTokenValido_ObtieneLaIdentidadDesdeElToken()
    {
        var client = _fixture.CreateClient();
        var login = await LoginAsync(client, PostgresApiFixture.UsernameActivo, PostgresApiFixture.Password);
        var tokens = await login.Content.ReadFromJsonAsync<LoginResponse>();

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokens!.AccessToken);

        var response = await client.GetAsync("/api/platform/auth/me");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var me = await response.Content.ReadFromJsonAsync<MeResponse>();
        Assert.NotNull(me);
        Assert.Equal(_fixture.UsuarioActivoId, me!.Id);
        Assert.Equal(PostgresApiFixture.UsernameActivo, me.Username);
        Assert.True(me.Activo);

        var crudo = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", crudo, StringComparison.OrdinalIgnoreCase);
    }
}
