using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Application.PlatformUsers;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class UsuarioEndpointsTests
{
    private static long _contadorRuc = 80000000000;
    private static long _contadorDni = 30000000;

    private readonly PostgresApiFixture _fixture;

    public UsuarioEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoSufijo() => Interlocked.Increment(ref _contadorDni).ToString("D8");

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record CrearUsuarioRequest(string Username, string Email, string Password, string Nombre);

    private sealed record EditarUsuarioRequest(string Username, string Email, string Nombre);

    private sealed record CambiarPasswordRequest(string Password);

    private sealed record UsuarioResponse(
        int Id, int OrganizacionId, string Username, string Email, string Nombre, bool Activo, DateTimeOffset FechaCreacion);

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

    private static string Ruta(int organizacionId) => $"/api/organizaciones/{organizacionId}/usuarios";

    private static CrearUsuarioRequest Solicitud(string username, string email)
        => new(username, email, "Secret123", "Administrador");

    [PostgresFact]
    public async Task Post_CreaUsuarioPersisteYNoExponePassword()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        var email = $"admin{sufijo}@optica.test";

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"admin{sufijo}", email));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        var crudo = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain("password", crudo, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Secret123", crudo);

        var creado = System.Text.Json.JsonSerializer.Deserialize<UsuarioResponse>(
            crudo, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web));
        Assert.NotNull(creado);
        Assert.True(creado!.Id > 0);
        Assert.Equal(organizacionId, creado.OrganizacionId);

        var obtenido = await client.GetFromJsonAsync<UsuarioResponse>($"{Ruta(organizacionId)}/{creado.Id}");
        Assert.NotNull(obtenido);
        Assert.Equal(email, obtenido!.Email);
    }

    [PostgresFact]
    public async Task Post_ElPasswordSeAlmacenaHasheado()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"admin{sufijo}", $"a{sufijo}@optica.test"));
        var creado = await response.Content.ReadFromJsonAsync<UsuarioResponse>();

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        var almacenado = await db.Usuarios.AsNoTracking().SingleAsync(u => u.Id == creado!.Id);
        Assert.NotEqual("Secret123", almacenado.PasswordHash);
        Assert.True(hasher.Verificar("Secret123", almacenado.PasswordHash));
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var s1 = NuevoSufijo();
        var activo = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"u{s1}", $"u{s1}@optica.test"));
        var activoDto = await activo.Content.ReadFromJsonAsync<UsuarioResponse>();
        var s2 = NuevoSufijo();
        var aDesactivar = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"v{s2}", $"v{s2}@optica.test"));
        var aDesactivarDto = await aDesactivar.Content.ReadFromJsonAsync<UsuarioResponse>();

        await client.PatchAsync($"{Ruta(organizacionId)}/{aDesactivarDto!.Id}/desactivar", null);

        var activos = await client.GetFromJsonAsync<List<UsuarioResponse>>($"{Ruta(organizacionId)}?activo=true");
        Assert.Contains(activos!, u => u.Id == activoDto!.Id);
        Assert.DoesNotContain(activos!, u => u.Id == aDesactivarDto.Id);

        var inactivos = await client.GetFromJsonAsync<List<UsuarioResponse>>($"{Ruta(organizacionId)}?activo=false");
        Assert.Contains(inactivos!, u => u.Id == aDesactivarDto.Id);
    }

    [PostgresFact]
    public async Task Put_EditaUsuario()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"u{sufijo}", $"u{sufijo}@optica.test"));
        var creado = await response.Content.ReadFromJsonAsync<UsuarioResponse>();

        var edit = await client.PutAsJsonAsync($"{Ruta(organizacionId)}/{creado!.Id}",
            new EditarUsuarioRequest($"root{sufijo}", $"root{sufijo}@optica.test", "Root"));

        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var editado = await edit.Content.ReadFromJsonAsync<UsuarioResponse>();
        Assert.Equal("Root", editado!.Nombre);
    }

    [PostgresFact]
    public async Task Patch_DesactivaYReactiva()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"u{sufijo}", $"u{sufijo}@optica.test"));
        var creado = await response.Content.ReadFromJsonAsync<UsuarioResponse>();

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/{creado!.Id}/desactivar", null)).StatusCode);
        Assert.False((await client.GetFromJsonAsync<UsuarioResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.Activo);

        Assert.Equal(HttpStatusCode.NoContent,
            (await client.PatchAsync($"{Ruta(organizacionId)}/{creado.Id}/reactivar", null)).StatusCode);
        Assert.True((await client.GetFromJsonAsync<UsuarioResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.Activo);
    }

    [PostgresFact]
    public async Task Patch_CambiaPassword()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"u{sufijo}", $"u{sufijo}@optica.test"));
        var creado = await response.Content.ReadFromJsonAsync<UsuarioResponse>();

        var cambio = await client.PatchAsync(
            $"{Ruta(organizacionId)}/{creado!.Id}/password",
            JsonContent.Create(new CambiarPasswordRequest("NuevaClave456")));

        Assert.Equal(HttpStatusCode.NoContent, cambio.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var almacenado = await db.Usuarios.AsNoTracking().SingleAsync(u => u.Id == creado.Id);
        Assert.True(hasher.Verificar("NuevaClave456", almacenado.PasswordHash));
    }

    [PostgresFact]
    public async Task Post_UsernameDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"admin{sufijo}", $"a{sufijo}@optica.test"));

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"ADMIN{sufijo}", $"b{sufijo}@optica.test"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_EmailDuplicadoCaseInsensitive_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"u{sufijo}", $"admin{sufijo}@optica.test"));

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud($"v{sufijo}", $"ADMIN{sufijo}@OPTICA.test"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_MismoUsernameEnOtrasOrganizaciones_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        await client.PostAsJsonAsync(Ruta(organizacionA), Solicitud($"bv-caja{sufijo}", $"a{sufijo}@optica.test"));

        var response = await client.PostAsJsonAsync(
            Ruta(organizacionB), Solicitud($"bv-caja{sufijo}", $"b{sufijo}@optica.test"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_MismoUsernameConMayusculasEnOtrasOrganizaciones_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        await client.PostAsJsonAsync(Ruta(organizacionA), Solicitud($"bv-caja{sufijo}", $"a{sufijo}@optica.test"));

        var response = await client.PostAsJsonAsync(
            Ruta(organizacionB), Solicitud($"BV-CAJA{sufijo}", $"b{sufijo}@optica.test"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_DistintoUsernameEnOtrasOrganizaciones_EsPermitido()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        await client.PostAsJsonAsync(Ruta(organizacionA), Solicitud($"bv-admin{sufijo}", $"admin{sufijo}@optica.test"));

        var response = await client.PostAsJsonAsync(
            Ruta(organizacionB), Solicitud($"sol-admin{sufijo}", $"admin{sufijo}@optica.test"));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_ConservandoSuPropioUsername_EsPermitido()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        var response = await client.PostAsJsonAsync(
            Ruta(organizacionId), Solicitud($"u{sufijo}", $"u{sufijo}@optica.test"));
        var creado = await response.Content.ReadFromJsonAsync<UsuarioResponse>();

        var edit = await client.PutAsJsonAsync(
            $"{Ruta(organizacionId)}/{creado!.Id}",
            new EditarUsuarioRequest($"u{sufijo}", $"nuevo{sufijo}@optica.test", "Nuevo"));

        Assert.Equal(HttpStatusCode.OK, edit.StatusCode);
        var editado = await edit.Content.ReadFromJsonAsync<UsuarioResponse>();
        Assert.Equal($"u{sufijo}", editado!.Username);
    }

    [PostgresFact]
    public async Task Put_UsernameDeOtroUsuarioDeOtraOrganizacion_Devuelve409()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        await client.PostAsJsonAsync(Ruta(organizacionA), Solicitud($"bv-caja{sufijo}", $"a{sufijo}@optica.test"));
        var response = await client.PostAsJsonAsync(
            Ruta(organizacionB), Solicitud($"sol-admin{sufijo}", $"b{sufijo}@optica.test"));
        var creado = await response.Content.ReadFromJsonAsync<UsuarioResponse>();

        var edit = await client.PutAsJsonAsync(
            $"{Ruta(organizacionB)}/{creado!.Id}",
            new EditarUsuarioRequest($"BV-CAJA{sufijo}", $"b{sufijo}@optica.test", "Sol"));

        Assert.Equal(HttpStatusCode.Conflict, edit.StatusCode);
    }

    [PostgresFact]
    public async Task UnicidadGlobalDeUsername_EstaEnPostgres()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        var username = $"global{sufijo}";
        await client.PostAsJsonAsync(Ruta(organizacionA), Solicitud(username, $"a{sufijo}@optica.test"));

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Usuarios.Add(Usuario.Crear(
            organizacionB,
            username.ToUpperInvariant(),
            $"b{sufijo}@optica.test",
            "hash",
            "Nombre",
            DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task Post_ConOrganizacionInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var sufijo = NuevoSufijo();

        var response = await client.PostAsJsonAsync(Ruta(99999999), Solicitud($"u{sufijo}", $"u{sufijo}@optica.test"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_UsuarioInexistente_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(client);

        var response = await client.GetAsync($"{Ruta(organizacionId)}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_UsuarioDeOtraOrganizacion_Devuelve404()
    {
        var client = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(client);
        var organizacionB = await CrearOrganizacionAsync(client);
        var sufijo = NuevoSufijo();
        var response = await client.PostAsJsonAsync(Ruta(organizacionA), Solicitud($"u{sufijo}", $"u{sufijo}@optica.test"));
        var creado = await response.Content.ReadFromJsonAsync<UsuarioResponse>();

        var otra = await client.GetAsync($"{Ruta(organizacionB)}/{creado!.Id}");

        Assert.Equal(HttpStatusCode.NotFound, otra.StatusCode);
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

        db.Usuarios.Add(Usuario.Crear(
            99999999, $"u{NuevoSufijo()}", $"u{NuevoSufijo()}@optica.test", "hash", "Nombre", DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
