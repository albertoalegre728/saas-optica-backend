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
public class VentaEndpointsTests
{
    private static long _contadorRuc = 88000000000;
    private static long _contadorDni = 73000000;
    private static long _contador = 93000000;

    private readonly PostgresApiFixture _fixture;

    public VentaEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoDni() => Interlocked.Increment(ref _contadorDni).ToString("D8");

    private static string NuevoTexto(string prefijo) =>
        $"{prefijo}-{Interlocked.Increment(ref _contador)}";

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record IdResponse(int Id);

    private sealed record CrearUsuarioRequest(string Username, string Email, string Password, string Nombre);

    private sealed record LoginRequest(string Username, string Password);

    private sealed record LoginResponse(string AccessToken, int ExpiresIn);

    private sealed record CrearTiendaRequest(string Nombre, string Direccion, string? Telefono, string? Celular);

    private sealed record AsignarTiendaRequest(int TiendaId);

    private sealed record CrearTrabajadorRequest(
        string TipoDocumento, string NumeroDocumento, string Nombres, string ApellidoPaterno,
        string ApellidoMaterno, DateOnly? FechaNacimiento, string? Direccion, string? Telefono,
        string? Celular, string? Email, string Cargo, string? Sexo, DateOnly? FechaIngreso);

    private sealed record CrearClienteRequest(
        string TipoCliente, string TipoDocumento, string NumeroDocumento,
        string? Nombres, string? ApellidoPaterno, string? ApellidoMaterno,
        DateOnly? FechaNacimiento, int? OcupacionId, string? Sexo, string? RazonSocial,
        string? Direccion, string? Telefono, string? Celular, string? Email);

    private sealed record CrearAccesorioRequest(
        string Codigo, string Descripcion, int FamiliaId,
        decimal PrecioCompra, decimal PrecioVenta, bool ManejaInventario);

    private sealed record CrearCorrelativoRequest(int TiendaId, string Serie, long NumeroInicial);

    private sealed record AbrirSesionRequest(
        int TiendaId, int TrabajadorId, decimal EfectivoApertura, string? Observacion);

    private sealed record CrearMotivoRequest(string Nombre);

    private sealed record DetalleVentaRequest(
        int ProductoId, string Descripcion, int Cantidad, decimal PrecioUnitario, decimal Descuento);

    private sealed record RegistrarVentaRequest(
        int ClienteId, int TrabajadorId, DateTimeOffset? FechaEntrega,
        string? Observacion, IReadOnlyList<DetalleVentaRequest> Detalles);

    private sealed record DetalleVentaResponse(
        int Id, int ProductoId, string Descripcion, int Cantidad, decimal PrecioUnitario,
        decimal PrecioCostoUnitario, decimal Descuento, decimal Importe, decimal Utilidad);

    private sealed record VentaResponse(
        int Id, DateTimeOffset Fecha, DateTimeOffset? FechaEntrega, int ClienteId,
        int TrabajadorId, int TiendaId, int SesionCajaId, string Serie, long Numero,
        decimal Total, string EstadoOrden, bool Activo, string? Observacion,
        int? MotivoAnulacionVentaId, string? MotivoAnulacionOtro,
        List<DetalleVentaResponse> Detalles);

    private sealed record Escenario(
        int OrganizacionId, int UsuarioId, int TiendaId, int TrabajadorId,
        int ClienteId, int ProductoId, int? SesionId, int? CorrelativoId,
        HttpClient Client, HttpClient Plataforma);

    private async Task<HttpClient> CrearClientePlataformaAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private HttpClient CrearClienteOrganizacion(int organizacionId, int usuarioId)
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenOrganizacion(organizacionId, usuarioId));
        return client;
    }

    private static async Task<int> LeerIdAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private static async Task<int> CrearOrganizacionAsync(HttpClient plataforma)
    {
        var response = await plataforma.PostAsJsonAsync(
            "/api/platform/organizaciones",
            new OrganizacionRequest(NuevoRuc(), "Óptica de Prueba S.A.C.", "Av. Prueba 123", null, null));
        return await LeerIdAsync(response);
    }

    private static async Task<(int Id, string Username, string Password)> CrearUsuarioAsync(
        HttpClient plataforma, int organizacionId)
    {
        var username = NuevoTexto("venta-user");
        const string password = "Secret123!";
        var response = await plataforma.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/usuarios",
            new CrearUsuarioRequest(username, $"{username}@optica.test", password, "Usuario"));
        var id = await LeerIdAsync(response);
        return (id, username, password);
    }

    private static async Task<int> CrearTiendaAsync(HttpClient client, int organizacionId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/tiendas",
            new CrearTiendaRequest(NuevoTexto("Tienda"), "Dirección", null, null));
        return await LeerIdAsync(response);
    }

    private static async Task AsignarTiendaAsync(HttpClient client, int usuarioId, int tiendaId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/usuarios/{usuarioId}/tiendas", new AsignarTiendaRequest(tiendaId));
        response.EnsureSuccessStatusCode();
    }

    private static async Task<int> CrearTrabajadorAsync(HttpClient client, int organizacionId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/trabajadores",
            new CrearTrabajadorRequest(
                "DNI", NuevoDni(), "Juan", "Pérez", "Gómez", null, null, null, null, null,
                "Vendedor", null, new DateOnly(2024, 1, 15)));
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearClienteAsync(HttpClient client, int organizacionId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/clientes",
            new CrearClienteRequest(
                "PERSONA_NATURAL", "DNI", NuevoDni(), "Cliente", "Prueba", "Venta",
                null, null, null, null, "Av. Prueba 123", null, null, null));
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearProductoAsync(HttpClient plataforma, HttpClient organizacion)
    {
        var familia = await plataforma.PostAsJsonAsync(
            "/api/familias", new { nombre = NuevoTexto("Familia"), descripcion = (string?)null });
        var familiaId = await LeerIdAsync(familia);
        var response = await organizacion.PostAsJsonAsync(
            "/api/productos/accesorios",
            new CrearAccesorioRequest(
                NuevoTexto("ACC"), "Producto de venta", familiaId, 50m, 100m, true));
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearCorrelativoAsync(
        HttpClient client, int tiendaId, long numeroInicial)
    {
        var response = await client.PostAsJsonAsync(
            "/api/correlativos-venta",
            new CrearCorrelativoRequest(tiendaId, "V001", numeroInicial));
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearSesionAsync(
        HttpClient client, int tiendaId, int trabajadorId)
    {
        var response = await client.PostAsJsonAsync(
            "/api/sesiones-caja",
            new AbrirSesionRequest(tiendaId, trabajadorId, 100m, null));
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearMotivoAsync(HttpClient plataforma)
    {
        var response = await plataforma.PostAsJsonAsync(
            "/api/motivos-anulacion-venta",
            new CrearMotivoRequest(NuevoTexto("Motivo")));
        return await LeerIdAsync(response);
    }

    private static async Task<HttpClient> LoginAsync(
        HttpClient client, string username, string password)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(username, password));
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        var autenticado = client;
        autenticado.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body!.AccessToken);
        return autenticado;
    }

    private async Task<Escenario> PrepararEscenarioAsync(
        bool conSesion = true, bool conCorrelativo = true)
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var (usuarioId, username, password) = await CrearUsuarioAsync(plataforma, organizacionId);
        var setup = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(setup, organizacionId);
        await AsignarTiendaAsync(setup, usuarioId, tiendaId);
        var trabajadorId = await CrearTrabajadorAsync(setup, organizacionId);
        var clienteId = await CrearClienteAsync(setup, organizacionId);
        var productoId = await CrearProductoAsync(plataforma, setup);
        int? correlativoId = null;
        int? sesionId = null;

        if (conCorrelativo)
        {
            correlativoId = await CrearCorrelativoAsync(setup, tiendaId, 1);
        }

        if (conSesion)
        {
            sesionId = await CrearSesionAsync(setup, tiendaId, trabajadorId);
        }

        var client = await LoginAsync(_fixture.CreateClient(), username, password);

        return new Escenario(
            organizacionId, usuarioId, tiendaId, trabajadorId, clienteId,
            productoId, sesionId, correlativoId, client, plataforma);
    }

    private static RegistrarVentaRequest Solicitud(
        Escenario e, int cantidad = 2, decimal precio = 100m, decimal descuento = 10m)
    {
        return new RegistrarVentaRequest(
            e.ClienteId, e.TrabajadorId, null, "Venta de prueba",
            new[]
            {
                new DetalleVentaRequest(
                    e.ProductoId, "Montura de prueba", cantidad, precio, descuento)
            });
    }

    [PostgresFact]
    public async Task Post_RegistraVentaConCorrelativoSnapshotsYCalculos()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.PostAsJsonAsync("/api/ventas", Solicitud(e));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var venta = await response.Content.ReadFromJsonAsync<VentaResponse>();
        Assert.NotNull(venta);
        Assert.Equal("V001", venta!.Serie);
        Assert.Equal(1, venta.Numero);
        Assert.Equal(190m, venta.Total);
        Assert.Equal("Pendiente", venta.EstadoOrden);
        Assert.True(venta.Activo);
        Assert.Equal(e.SesionId, venta.SesionCajaId);
        var detalle = Assert.Single(venta.Detalles);
        Assert.Equal("Montura de prueba", detalle.Descripcion);
        Assert.Equal(50m, detalle.PrecioCostoUnitario);
        Assert.Equal(190m, detalle.Importe);
        Assert.Equal(90m, detalle.Utilidad);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Ventas.CountAsync(v => v.Id == venta.Id));
        Assert.Single(await db.DetalleVentas.Where(d => d.VentaId == venta.Id).ToListAsync());
    }

    [PostgresFact]
    public async Task Post_SinSesionDeCaja_Devuelve409()
    {
        var e = await PrepararEscenarioAsync(conSesion: false);

        var response = await e.Client.PostAsJsonAsync("/api/ventas", Solicitud(e));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_SinCorrelativo_Devuelve404()
    {
        var e = await PrepararEscenarioAsync(conCorrelativo: false);

        var response = await e.Client.PostAsJsonAsync("/api/ventas", Solicitud(e));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConCorrelativoInactivo_Devuelve409()
    {
        var e = await PrepararEscenarioAsync();
        await e.Client.PatchAsync($"/api/correlativos-venta/{e.CorrelativoId}/desactivar", null);

        var response = await e.Client.PostAsJsonAsync("/api/ventas", Solicitud(e));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_DosVentasConcurrentes_AsignanNumerosDistintos()
    {
        var e = await PrepararEscenarioAsync();
        var token = e.Client.DefaultRequestHeaders.Authorization!.Parameter;
        var clientA = _fixture.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var clientB = _fixture.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var solicitud = Solicitud(e);

        var respuestas = await Task.WhenAll(
            clientA.PostAsJsonAsync("/api/ventas", solicitud),
            clientB.PostAsJsonAsync("/api/ventas", solicitud));

        Assert.All(respuestas, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        var ventas = new List<VentaResponse>();
        foreach (var respuesta in respuestas)
        {
            ventas.Add((await respuesta.Content.ReadFromJsonAsync<VentaResponse>())!);
        }

        Assert.Equal(2, ventas.Select(v => v.Numero).Distinct().Count());
        Assert.Equal(new long[] { 1, 2 }, ventas.Select(v => v.Numero).OrderBy(n => n));
    }

    [PostgresFact]
    public async Task Put_EstadoOrdenYAnulacion()
    {
        var e = await PrepararEscenarioAsync();
        var venta = (await (await e.Client.PostAsJsonAsync("/api/ventas", Solicitud(e)))
            .Content.ReadFromJsonAsync<VentaResponse>())!;

        var estado = await e.Client.PatchAsJsonAsync(
            $"/api/ventas/{venta.Id}/estado-orden", new { estadoOrden = "Preparado" });
        Assert.Equal(HttpStatusCode.OK, estado.StatusCode);
        Assert.Equal("Preparado", (await estado.Content.ReadFromJsonAsync<VentaResponse>())!.EstadoOrden);

        var motivoId = await CrearMotivoAsync(e.Plataforma);
        var anulada = await e.Client.PatchAsJsonAsync(
            $"/api/ventas/{venta.Id}/anular", new { motivoAnulacionVentaId = motivoId });
        Assert.Equal(HttpStatusCode.OK, anulada.StatusCode);
        var cuerpo = await anulada.Content.ReadFromJsonAsync<VentaResponse>();
        Assert.False(cuerpo!.Activo);
        Assert.Equal(motivoId, cuerpo.MotivoAnulacionVentaId);
        Assert.Null(cuerpo.MotivoAnulacionOtro);

        var segunda = await e.Client.PatchAsJsonAsync(
            $"/api/ventas/{venta.Id}/anular", new { motivoAnulacionOtro = "Otro" });
        Assert.Equal(HttpStatusCode.Conflict, segunda.StatusCode);
    }

    [PostgresFact]
    public async Task Get_ListaYConsultas()
    {
        var e = await PrepararEscenarioAsync();
        var venta = await CrearVentaAsync(e);

        var porId = await e.Client.GetFromJsonAsync<VentaResponse>($"/api/ventas/{venta.Id}");
        Assert.Equal(venta.Id, porId!.Id);
        Assert.Single(porId.Detalles);

        var porCliente = await e.Client.GetFromJsonAsync<List<VentaResponse>>(
            $"/api/ventas?clienteId={e.ClienteId}");
        Assert.Contains(porCliente!, v => v.Id == venta.Id);

        var activas = await e.Client.GetFromJsonAsync<List<VentaResponse>>(
            "/api/ventas?activo=true");
        Assert.Contains(activas!, v => v.Id == venta.Id);

        var preparadas = await e.Client.GetFromJsonAsync<List<VentaResponse>>(
            "/api/ventas?estadoOrden=Preparado");
        Assert.Empty(preparadas!);
    }

    [PostgresFact]
    public async Task Get_VentaDeTiendaNoAutorizada_Devuelve404()
    {
        var e = await PrepararEscenarioAsync();
        var venta = await CrearVentaAsync(e);
        var otroUsuario = await CrearUsuarioAsync(e.Plataforma, e.OrganizacionId);
        var setupB = CrearClienteOrganizacion(e.OrganizacionId, otroUsuario.Id);
        var tiendaB = await CrearTiendaAsync(setupB, e.OrganizacionId);
        await AsignarTiendaAsync(setupB, otroUsuario.Id, tiendaB);
        var clientB = await LoginAsync(_fixture.CreateClient(), otroUsuario.Username, otroUsuario.Password);

        var response = await clientB.GetAsync($"/api/ventas/{venta.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_TokenDePlataforma_Devuelve403()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Plataforma.PostAsJsonAsync("/api/ventas", Solicitud(e));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_SinToken_Devuelve401()
    {
        var e = await PrepararEscenarioAsync();
        var client = _fixture.CreateClient();

        var response = await client.PostAsJsonAsync("/api/ventas", Solicitud(e));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task UnicidadDeNumeracion_EstaEnPostgres()
    {
        var e = await PrepararEscenarioAsync();
        var venta = await CrearVentaAsync(e);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Ventas.Add(Venta.Crear(
            e.ClienteId, e.TrabajadorId, e.TiendaId, e.SesionId!.Value,
            venta.Serie, venta.Numero, 0m, null, null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }

    [PostgresFact]
    public async Task SiFallaLaVenta_SeRevierteElCorrelativo()
    {
        var e = await PrepararEscenarioAsync();
        var existente = await CrearVentaAsync(e);
        var corre = await ObtenerCorrelativoAsync(e.CorrelativoId!.Value);
        var siguiente = corre + 1;

        using (var scope = _fixture.Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Ventas.Add(Venta.Crear(
                e.ClienteId, e.TrabajadorId, e.TiendaId, e.SesionId!.Value,
                existente.Serie, siguiente, 0m, null, null, DateTimeOffset.UtcNow));
            await db.SaveChangesAsync();
        }

        var response = await e.Client.PostAsJsonAsync("/api/ventas", Solicitud(e));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(corre, await ObtenerCorrelativoAsync(e.CorrelativoId!.Value));
    }

    private static async Task<VentaResponse> CrearVentaAsync(Escenario e)
    {
        var response = await e.Client.PostAsJsonAsync("/api/ventas", Solicitud(e));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<VentaResponse>())!;
    }

    private async Task<long> ObtenerCorrelativoAsync(int correlativoId)
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.CorrelativosVenta
            .AsNoTracking()
            .Where(c => c.Id == correlativoId)
            .Select(c => c.UltimoNumero)
            .SingleAsync();
    }
}
