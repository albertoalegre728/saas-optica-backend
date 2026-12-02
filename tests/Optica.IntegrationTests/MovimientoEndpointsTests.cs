using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Infrastructure.Persistence;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class MovimientoEndpointsTests
{
    private static long _contadorRuc = 85000000000;
    private static long _contadorDni = 71000000;
    private static long _contador = 80000000;

    private readonly PostgresApiFixture _fixture;

    public MovimientoEndpointsTests(PostgresApiFixture fixture)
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

    private sealed record CrearTiendaRequest(string Nombre, string Direccion, string? Telefono, string? Celular);

    private sealed record AsignarTiendaRequest(int TiendaId);

    private sealed record CrearUbicacionRequest(string Nombre);

    private sealed record CrearTrabajadorRequest(
        string TipoDocumento, string NumeroDocumento, string Nombres, string ApellidoPaterno,
        string ApellidoMaterno, DateOnly? FechaNacimiento, string? Direccion, string? Telefono,
        string? Celular, string? Email, string Cargo, string? Sexo, DateOnly? FechaIngreso);

    private sealed record CausaRequest(string Descripcion);

    private sealed record CrearAccesorioRequest(
        string Codigo, string Descripcion, int FamiliaId,
        decimal PrecioCompra, decimal PrecioVenta, bool ManejaInventario);

    private sealed record DetalleRequest(
        int ProductoId, int Cantidad, decimal PrecioCompra, decimal PrecioVenta);

    private sealed record IngresoRequest(
        int CausaId, int TrabajadorId, string? DocumentoOrigenTipo, int? DocumentoOrigenId,
        string? Observacion, int UbicacionId, IReadOnlyList<DetalleRequest> Detalles);

    private sealed record SalidaRequest(
        int CausaId, int TrabajadorId, string? DocumentoOrigenTipo, int? DocumentoOrigenId,
        string? Observacion, int UbicacionId, IReadOnlyList<DetalleRequest> Detalles);

    private sealed record TransferenciaRequest(
        int CausaId, int TrabajadorId, string? DocumentoOrigenTipo, int? DocumentoOrigenId,
        string? Observacion, int UbicacionOrigenId, int UbicacionDestinoId,
        IReadOnlyList<DetalleRequest> Detalles);

    private sealed record DetalleResponse(
        int Id, int ProductoId, int UbicacionId, string Sentido, int Cantidad,
        decimal PrecioCompra, decimal PrecioVenta);

    private sealed record MovimientoResponse(
        int Id, int OrganizacionId, DateTimeOffset FechaHora, string TipoMovimiento,
        int CausaId, int TrabajadorId, int UsuarioId, string? DocumentoOrigenTipo,
        int? DocumentoOrigenId, string? Observacion, List<DetalleResponse> Detalles);

    private sealed record Escenario(
        int OrganizacionId, int UsuarioId, int TrabajadorId, int CausaId, int FamiliaId,
        int ProductoId, int TiendaId, int UbicacionId, HttpClient Client, HttpClient Plataforma);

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

    private static async Task<int> CrearUsuarioAsync(HttpClient plataforma, int organizacionId)
    {
        var username = NuevoTexto("mov-user");
        var response = await plataforma.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/usuarios",
            new CrearUsuarioRequest(username, $"{username}@optica.test", "Secret123!", "Usuario"));
        return await LeerIdAsync(response);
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

    private static async Task<int> CrearUbicacionAsync(HttpClient client, int tiendaId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/tiendas/{tiendaId}/ubicaciones-inventario",
            new CrearUbicacionRequest(NuevoTexto("ESTANTE")));
        return await LeerIdAsync(response);
    }

    private static async Task QuitarTiendaAsync(HttpClient client, int usuarioId, int tiendaId)
    {
        var response = await client.DeleteAsync($"/api/usuarios/{usuarioId}/tiendas/{tiendaId}");
        response.EnsureSuccessStatusCode();
    }

    private static async Task<int> CrearCausaAsync(HttpClient plataforma)
    {
        var response = await plataforma.PostAsJsonAsync(
            "/api/causas-movimiento",
            new CausaRequest(NuevoTexto("CAUSA")));
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearTrabajadorAsync(
        HttpClient client, int organizacionId)
    {
        var response = await client.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/trabajadores",
            new CrearTrabajadorRequest(
                "DNI", NuevoDni(), "Juan", "Pérez", "Gómez", null, null, null, null, null,
                "Vendedor", null, new DateOnly(2024, 1, 15)));
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearFamiliaAsync(HttpClient plataforma)
    {
        var response = await plataforma.PostAsJsonAsync(
            "/api/familias",
            new { nombre = NuevoTexto("Familia"), descripcion = (string?)null });
        return await LeerIdAsync(response);
    }

    private static async Task<int> CrearProductoAsync(
        HttpClient client, int familiaId)
    {
        var response = await client.PostAsJsonAsync(
            "/api/productos/accesorios",
            new CrearAccesorioRequest(
                NuevoTexto("ACC"), "Producto de prueba", familiaId, 50m, 100m, true));
        return await LeerIdAsync(response);
    }

    private async Task<Escenario> PrepararEscenarioAsync()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var usuarioId = await CrearUsuarioAsync(plataforma, organizacionId);
        var client = CrearClienteOrganizacion(organizacionId, usuarioId);
        var tiendaId = await CrearTiendaAsync(client, organizacionId);
        await AsignarTiendaAsync(client, usuarioId, tiendaId);
        var ubicacionId = await CrearUbicacionAsync(client, tiendaId);
        var causaId = await CrearCausaAsync(plataforma);
        var trabajadorId = await CrearTrabajadorAsync(client, organizacionId);
        var familiaId = await CrearFamiliaAsync(plataforma);
        var productoId = await CrearProductoAsync(client, familiaId);

        return new Escenario(
            organizacionId, usuarioId, trabajadorId, causaId, familiaId,
            productoId, tiendaId, ubicacionId, client, plataforma);
    }

    private static IngresoRequest Ingreso(
        Escenario e, int cantidad = 10, decimal precioCompra = 50m, decimal precioVenta = 100m,
        int? productoId = null, int? ubicacionId = null)
    {
        return new IngresoRequest(
            e.CausaId, e.TrabajadorId, null, null, "Ingreso de prueba",
            ubicacionId ?? e.UbicacionId,
            new[] { new DetalleRequest(productoId ?? e.ProductoId, cantidad, precioCompra, precioVenta) });
    }

    private static SalidaRequest Salida(
        Escenario e, int cantidad = 4, int? productoId = null, int? ubicacionId = null)
    {
        return new SalidaRequest(
            e.CausaId, e.TrabajadorId, null, null, "Salida de prueba",
            ubicacionId ?? e.UbicacionId,
            new[] { new DetalleRequest(productoId ?? e.ProductoId, cantidad, 50m, 100m) });
    }

    private static TransferenciaRequest Transferencia(
        Escenario e, int origenId, int destinoId, int cantidad = 3, int? productoId = null)
    {
        return new TransferenciaRequest(
            e.CausaId, e.TrabajadorId, null, null, "Transferencia de prueba",
            origenId, destinoId,
            new[] { new DetalleRequest(productoId ?? e.ProductoId, cantidad, 50m, 100m) });
    }

    [PostgresFact]
    public async Task Post_Ingreso_IncrementaStockYCreaDetalle()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.PostAsJsonAsync("/api/movimientos/ingresos", Ingreso(e, 12));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var movimiento = await response.Content.ReadFromJsonAsync<MovimientoResponse>();
        Assert.NotNull(movimiento);
        Assert.Equal("INGRESO", movimiento!.TipoMovimiento);
        Assert.Equal(e.OrganizacionId, movimiento.OrganizacionId);
        Assert.Equal(e.UsuarioId, movimiento.UsuarioId);
        var detalle = Assert.Single(movimiento.Detalles);
        Assert.Equal("ENTRADA", detalle.Sentido);
        Assert.Equal(12, detalle.Cantidad);
        Assert.Equal(50m, detalle.PrecioCompra);
        Assert.Equal(100m, detalle.PrecioVenta);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(await db.Movimientos.AnyAsync(m => m.Id == movimiento.Id));
        var inventario = await db.Inventarios.SingleAsync(
            i => i.ProductoId == e.ProductoId && i.UbicacionId == e.UbicacionId);
        Assert.Equal(12, inventario.Cantidad);
    }

    [PostgresFact]
    public async Task Post_Salida_DescuentaStock()
    {
        var e = await PrepararEscenarioAsync();
        await e.Client.PostAsJsonAsync("/api/movimientos/ingresos", Ingreso(e, 10));

        var response = await e.Client.PostAsJsonAsync("/api/movimientos/salidas", Salida(e, 4));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var movimiento = await response.Content.ReadFromJsonAsync<MovimientoResponse>();
        Assert.Equal("SALIDA", movimiento!.TipoMovimiento);
        Assert.Equal("SALIDA", movimiento.Detalles.Single().Sentido);
        Assert.Equal(6, await ObtenerCantidadAsync(e));
    }

    [PostgresFact]
    public async Task Post_SalidaSinStock_Devuelve409YNoCreaMovimiento()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.PostAsJsonAsync("/api/movimientos/salidas", Salida(e, 1));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.Movimientos.AnyAsync(m => m.OrganizacionId == e.OrganizacionId));
        Assert.Equal(0, await ObtenerCantidadAsync(e));
    }

    [PostgresFact]
    public async Task Post_Transferencia_MueveStockEntreUbicaciones()
    {
        var e = await PrepararEscenarioAsync();
        var destino = await CrearUbicacionAsync(e.Client, e.TiendaId);
        await e.Client.PostAsJsonAsync("/api/movimientos/ingresos", Ingreso(e, 10));

        var response = await e.Client.PostAsJsonAsync(
            "/api/movimientos/transferencias", Transferencia(e, e.UbicacionId, destino, 3));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var movimiento = await response.Content.ReadFromJsonAsync<MovimientoResponse>();
        Assert.Equal("TRANSFERENCIA", movimiento!.TipoMovimiento);
        Assert.Equal(2, movimiento.Detalles.Count);
        Assert.Contains(movimiento.Detalles, d => d.Sentido == "SALIDA" && d.UbicacionId == e.UbicacionId);
        Assert.Contains(movimiento.Detalles, d => d.Sentido == "ENTRADA" && d.UbicacionId == destino);
        Assert.Equal(7, await ObtenerCantidadAsync(e));
        Assert.Equal(3, await ObtenerCantidadAsync(e, ubicacionId: destino));
    }

    [PostgresFact]
    public async Task Post_TransferenciaEntreTiendas_MismaOrganizacion_EsPermitida()
    {
        var e = await PrepararEscenarioAsync();
        var tiendaB = await CrearTiendaAsync(e.Client, e.OrganizacionId);
        await AsignarTiendaAsync(e.Client, e.UsuarioId, tiendaB);
        var destino = await CrearUbicacionAsync(e.Client, tiendaB);
        await e.Client.PostAsJsonAsync("/api/movimientos/ingresos", Ingreso(e, 5));

        var response = await e.Client.PostAsJsonAsync(
            "/api/movimientos/transferencias", Transferencia(e, e.UbicacionId, destino, 2));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(3, await ObtenerCantidadAsync(e));
        Assert.Equal(2, await ObtenerCantidadAsync(e, ubicacionId: destino));
    }

    [PostgresFact]
    public async Task Post_ConCausaInactiva_Devuelve400()
    {
        var e = await PrepararEscenarioAsync();
        await e.Plataforma.PatchAsync($"/api/causas-movimiento/{e.CausaId}/desactivar", null);

        var response = await e.Client.PostAsJsonAsync("/api/movimientos/ingresos", Ingreso(e));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConUbicacionNoAsignada_Devuelve403()
    {
        var e = await PrepararEscenarioAsync();
        var tiendaSinAsignar = await CrearTiendaAsync(e.Client, e.OrganizacionId);
        await AsignarTiendaAsync(e.Client, e.UsuarioId, tiendaSinAsignar);
        var ubicacionSinAsignar = await CrearUbicacionAsync(e.Client, tiendaSinAsignar);
        await QuitarTiendaAsync(e.Client, e.UsuarioId, tiendaSinAsignar);

        var response = await e.Client.PostAsJsonAsync(
            "/api/movimientos/ingresos",
            Ingreso(e, ubicacionId: ubicacionSinAsignar));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConTokenDePlataforma_Devuelve403()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Plataforma.PostAsJsonAsync("/api/movimientos/ingresos", Ingreso(e));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();
        var e = await PrepararEscenarioAsync();

        var response = await client.PostAsJsonAsync("/api/movimientos/ingresos", Ingreso(e));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_DocumentoOrigenParcial_Devuelve400()
    {
        var e = await PrepararEscenarioAsync();
        var solicitud = Ingreso(e) with { DocumentoOrigenTipo = "VENTA" };

        var response = await e.Client.PostAsJsonAsync("/api/movimientos/ingresos", solicitud);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_CantidadInvalida_Devuelve400()
    {
        var e = await PrepararEscenarioAsync();

        var response = await e.Client.PostAsJsonAsync(
            "/api/movimientos/ingresos", Ingreso(e, cantidad: 0));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Get_MovimientoPorIdYListadoConFiltros()
    {
        var e = await PrepararEscenarioAsync();
        var ingreso = await e.Client.PostAsJsonAsync("/api/movimientos/ingresos", Ingreso(e, 10));
        var creado = await ingreso.Content.ReadFromJsonAsync<MovimientoResponse>();
        await e.Client.PostAsJsonAsync("/api/movimientos/salidas", Salida(e, 2));

        var porId = await e.Client.GetFromJsonAsync<MovimientoResponse>(
            $"/api/movimientos/{creado!.Id}");
        Assert.Equal(creado.Id, porId!.Id);
        Assert.Single(porId.Detalles);

        var todos = await e.Client.GetFromJsonAsync<List<MovimientoResponse>>("/api/movimientos");
        Assert.Equal(2, todos!.Count);

        var porProducto = await e.Client.GetFromJsonAsync<List<MovimientoResponse>>(
            $"/api/movimientos?productoId={e.ProductoId}");
        Assert.Equal(2, porProducto!.Count);

        var porUbicacion = await e.Client.GetFromJsonAsync<List<MovimientoResponse>>(
            $"/api/movimientos?ubicacionId={e.UbicacionId}");
        Assert.Equal(2, porUbicacion!.Count);

        var inexistente = await e.Client.GetFromJsonAsync<List<MovimientoResponse>>(
            "/api/movimientos?productoId=99999999");
        Assert.Empty(inexistente!);
    }

    [PostgresFact]
    public async Task SalidasConcurrentes_NoDejanStockNegativo()
    {
        var e = await PrepararEscenarioAsync();
        await e.Client.PostAsJsonAsync("/api/movimientos/ingresos", Ingreso(e, 1));
        var token = _fixture.CrearTokenOrganizacion(e.OrganizacionId, e.UsuarioId);
        var clientA = _fixture.CreateClient();
        clientA.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        var clientB = _fixture.CreateClient();
        clientB.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var respuestas = await Task.WhenAll(
            clientA.PostAsJsonAsync("/api/movimientos/salidas", Salida(e, 1)),
            clientB.PostAsJsonAsync("/api/movimientos/salidas", Salida(e, 1)));

        Assert.Contains(respuestas, r => r.StatusCode == HttpStatusCode.Created);
        Assert.Contains(respuestas, r => r.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal(0, await ObtenerCantidadAsync(e));

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(2, await db.Movimientos.CountAsync(m => m.OrganizacionId == e.OrganizacionId));
    }

    [PostgresFact]
    public async Task SalidaMultilineaConUnaSinStock_RevierteTodo()
    {
        var e = await PrepararEscenarioAsync();
        var productoB = await CrearProductoAsync(e.Client, e.FamiliaId);
        await e.Client.PostAsJsonAsync(
            "/api/movimientos/ingresos",
            new IngresoRequest(
                e.CausaId, e.TrabajadorId, null, null, "Ingreso mixto", e.UbicacionId,
                new[]
                {
                    new DetalleRequest(e.ProductoId, 10, 50m, 100m),
                    new DetalleRequest(productoB, 1, 50m, 100m)
                }));

        var response = await e.Client.PostAsJsonAsync(
            "/api/movimientos/salidas",
            new SalidaRequest(
                e.CausaId, e.TrabajadorId, null, null, "Salida mixta", e.UbicacionId,
                new[]
                {
                    new DetalleRequest(e.ProductoId, 5, 50m, 100m),
                    new DetalleRequest(productoB, 5, 50m, 100m)
                }));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(10, await ObtenerCantidadAsync(e));
        Assert.Equal(1, await ObtenerCantidadAsync(e, productoId: productoB));

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.Equal(1, await db.Movimientos.CountAsync(m => m.OrganizacionId == e.OrganizacionId));
    }

    private async Task<int> ObtenerCantidadAsync(
        Escenario e, int? productoId = null, int? ubicacionId = null)
    {
        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var inventario = await db.Inventarios.AsNoTracking().SingleOrDefaultAsync(
            i => i.ProductoId == (productoId ?? e.ProductoId) &&
                 i.UbicacionId == (ubicacionId ?? e.UbicacionId));

        return inventario?.Cantidad ?? 0;
    }
}
