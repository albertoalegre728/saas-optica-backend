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
public class TrabajadorEndpointsTests
{
    private static long _contadorRuc = 10000000000;
    private static long _contadorDni = 50000000;

    private readonly PostgresApiFixture _fixture;

    public TrabajadorEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoDni() => (Interlocked.Increment(ref _contadorDni) % 100000000).ToString("D8");

    private sealed record OrganizacionRequest(string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record OrganizacionIdResponse(int Id);

    private sealed record CrearUsuarioRequest(string Username, string Email, string Password, string Nombre);

    private sealed record UsuarioIdResponse(int Id);

    private sealed record CrearTrabajadorRequest(
        string? TipoDocumento, string NumeroDocumento, string Nombres, string ApellidoPaterno, string ApellidoMaterno,
        DateOnly? FechaNacimiento, string? Direccion, string? Telefono, string? Celular, string? Email,
        string Cargo, string? Sexo, DateOnly? FechaIngreso);

    private sealed record TrabajadorResponse(
        int Id, int OrganizacionId, string? TipoDocumento, string NumeroDocumento, string Nombres,
        string ApellidoPaterno, string ApellidoMaterno, DateOnly? FechaNacimiento, string? Direccion,
        string? Telefono, string? Celular, string? Email, string Cargo, string? Sexo, DateOnly FechaIngreso,
        DateOnly? FechaCese, int? UsuarioId, bool Activo, DateTimeOffset FechaCreacion);

    private sealed record DesactivarRequest(DateOnly? FechaCese);

    private sealed record AsociarUsuarioRequest(int UsuarioId);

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

    private static async Task<int> CrearUsuarioAsync(HttpClient client, int organizacionId)
    {
        var sufijo = NuevoDni();
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/usuarios",
            new CrearUsuarioRequest($"u{sufijo}", $"u{sufijo}@optica.test", "Secret123", "Nombre"));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<UsuarioIdResponse>())!.Id;
    }

    private static string Ruta(int organizacionId) => $"/api/organizaciones/{organizacionId}/trabajadores";

    private static CrearTrabajadorRequest Solicitud(string? documento = null)
    {
        return new CrearTrabajadorRequest(
            "DNI", documento ?? NuevoDni(), "Juan", "Pérez", "Gómez",
            new DateOnly(1990, 5, 20), "Av. Grau 123", "073300000", "999888777",
            "juan@optica.test", "Vendedor", "MASCULINO", new DateOnly(2024, 1, 15));
    }

    [PostgresFact]
    public async Task Post_CreaTrabajadorYPersisteEnPostgres()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var dni = NuevoDni();

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud(dni));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var creado = await response.Content.ReadFromJsonAsync<TrabajadorResponse>();
        Assert.NotNull(creado);
        Assert.Equal(organizacionId, creado!.OrganizacionId);
        Assert.Equal(dni, creado.NumeroDocumento);
        Assert.True(creado.Activo);
        Assert.Null(creado.UsuarioId);
        Assert.Null(creado.FechaCese);

        var obtenido = await client.GetFromJsonAsync<TrabajadorResponse>($"{Ruta(organizacionId)}/{creado.Id}");
        Assert.Equal(dni, obtenido!.NumeroDocumento);
    }

    [PostgresFact]
    public async Task Get_ListaYFiltraPorActivo()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var primero = await CrearTrabajadorAsync(client, organizacionId);
        var segundo = await CrearTrabajadorAsync(client, organizacionId);

        await client.PatchAsync($"{Ruta(organizacionId)}/{segundo.Id}/desactivar",
            JsonContent.Create(new DesactivarRequest(null)));

        var activos = await client.GetFromJsonAsync<List<TrabajadorResponse>>($"{Ruta(organizacionId)}?activo=true");
        Assert.Contains(activos!, t => t.Id == primero.Id);
        Assert.DoesNotContain(activos!, t => t.Id == segundo.Id);
    }

    [PostgresFact]
    public async Task Put_EditaTrabajador()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creado = await CrearTrabajadorAsync(client, organizacionId);

        var response = await client.PutAsJsonAsync($"{Ruta(organizacionId)}/{creado.Id}", new CrearTrabajadorRequest(
            "DNI", creado.NumeroDocumento, "María", "López", "Díaz", null, null, null, null, null,
            "Supervisor", "FEMENINO", new DateOnly(2024, 2, 1)));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var editado = await response.Content.ReadFromJsonAsync<TrabajadorResponse>();
        Assert.Equal("Supervisor", editado!.Cargo);
    }

    [PostgresFact]
    public async Task Patch_DesactivaConFechaYReactiva()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creado = await CrearTrabajadorAsync(client, organizacionId);

        var desactivar = await client.PatchAsync($"{Ruta(organizacionId)}/{creado.Id}/desactivar",
            JsonContent.Create(new DesactivarRequest(new DateOnly(2026, 6, 30))));
        Assert.Equal(HttpStatusCode.NoContent, desactivar.StatusCode);

        var inactivo = await client.GetFromJsonAsync<TrabajadorResponse>($"{Ruta(organizacionId)}/{creado.Id}");
        Assert.False(inactivo!.Activo);
        Assert.Equal(new DateOnly(2026, 6, 30), inactivo.FechaCese);

        var reactivar = await client.PatchAsync($"{Ruta(organizacionId)}/{creado.Id}/reactivar", null);
        Assert.Equal(HttpStatusCode.NoContent, reactivar.StatusCode);

        var reactivado = await client.GetFromJsonAsync<TrabajadorResponse>($"{Ruta(organizacionId)}/{creado.Id}");
        Assert.True(reactivado!.Activo);
        Assert.Null(reactivado.FechaCese);
    }

    [PostgresFact]
    public async Task Put_AsociaYDelete_DesasociaUsuario()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var creado = await CrearTrabajadorAsync(client, organizacionId);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);

        var asociar = await client.PutAsJsonAsync(
            $"{Ruta(organizacionId)}/{creado.Id}/usuario", new AsociarUsuarioRequest(usuarioId));
        Assert.Equal(HttpStatusCode.OK, asociar.StatusCode);
        Assert.Equal(usuarioId, (await asociar.Content.ReadFromJsonAsync<TrabajadorResponse>())!.UsuarioId);

        var desasociar = await client.DeleteAsync($"{Ruta(organizacionId)}/{creado.Id}/usuario");
        Assert.Equal(HttpStatusCode.NoContent, desasociar.StatusCode);
        Assert.Null((await client.GetFromJsonAsync<TrabajadorResponse>($"{Ruta(organizacionId)}/{creado.Id}"))!.UsuarioId);
    }

    [PostgresFact]
    public async Task Put_AsociarUsuarioDeOtraOrganizacion_Devuelve404()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var creado = await CrearTrabajadorAsync(clientA, organizacionA);
        var usuarioB = await CrearUsuarioAsync(plataforma, organizacionB);

        var response = await clientA.PutAsJsonAsync(
            $"{Ruta(organizacionA)}/{creado.Id}/usuario", new AsociarUsuarioRequest(usuarioB));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Put_AsociarUsuarioYaAsociado_Devuelve409()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var primero = await CrearTrabajadorAsync(client, organizacionId);
        var segundo = await CrearTrabajadorAsync(client, organizacionId);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        await client.PutAsJsonAsync($"{Ruta(organizacionId)}/{primero.Id}/usuario", new AsociarUsuarioRequest(usuarioId));

        var response = await client.PutAsJsonAsync(
            $"{Ruta(organizacionId)}/{segundo.Id}/usuario", new AsociarUsuarioRequest(usuarioId));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_DocumentoDuplicado_Devuelve409()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);
        var dni = NuevoDni();
        await CrearTrabajadorAsync(client, organizacionId, dni);

        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud(dni));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConDniInvalido_Devuelve400()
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
    public async Task Get_TrabajadorInexistente_Devuelve404()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var client = await CrearClienteHttpOrganizacionAsync(organizacionId);

        var response = await client.GetAsync($"{Ruta(organizacionId)}/99999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_TrabajadorDeOtraOrganizacion_Devuelve403()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var trabajador = await CrearTrabajadorAsync(clientA, organizacionA);

        var response = await clientA.GetAsync($"{Ruta(organizacionB)}/{trabajador.Id}");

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

        db.Trabajadores.Add(Trabajador.Crear(
            99999999, TipoDocumentoTrabajador.DNI, NuevoDni(), "Juan", "Pérez", "Gómez", null, null, null, null, null,
            "Vendedor", null, new DateOnly(2024, 1, 15), DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task ForeignKeyCompuesta_ImpideAsociarUsuarioDeOtraOrganizacion()
    {
        var plataforma = await CrearClienteHttpAutenticadoAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var clientA = await CrearClienteHttpOrganizacionAsync(organizacionA);
        var trabajador = await CrearTrabajadorAsync(clientA, organizacionA);
        var usuarioB = await CrearUsuarioAsync(plataforma, organizacionB);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var entidad = await db.Trabajadores.SingleAsync(t => t.Id == trabajador.Id);
        entidad.AsociarUsuario(usuarioB);

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    private static async Task<TrabajadorResponse> CrearTrabajadorAsync(HttpClient client, int organizacionId, string? documento = null)
    {
        var response = await client.PostAsJsonAsync(Ruta(organizacionId), Solicitud(documento));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TrabajadorResponse>())!;
    }
}
