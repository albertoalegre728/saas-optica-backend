using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Optica.Application.Common;
using Optica.Application.Productos.DTOs;
using Optica.Domain.Entities;
using Optica.Infrastructure.Persistence;
using Xunit;

namespace Optica.IntegrationTests;

[Collection("postgres")]
public class ProductoEndpointsTests
{
    private static long _contadorRuc = 83000000000;
    private static long _contador = 50000000;

    private readonly PostgresApiFixture _fixture;

    public ProductoEndpointsTests(PostgresApiFixture fixture)
    {
        _fixture = fixture;
    }

    private static string NuevoRuc() => Interlocked.Increment(ref _contadorRuc).ToString("D11");

    private static string NuevoTexto(string prefijo) =>
        $"{prefijo}-{Interlocked.Increment(ref _contador)}";

    private sealed record OrganizacionRequest(
        string Ruc, string RazonSocial, string Direccion, string? Telefono, string? Celular);

    private sealed record IdResponse(int Id);

    private sealed record CrearProveedorRequest(
        string Ruc, string RazonSocial, string? NombreComercial,
        string? Direccion, string? Telefono, string? Celular, string? Email);

    private sealed record CrearLaboratorioRequest(int ProveedorId);

    private sealed record ProductoResponse(
        int Id, string Codigo, string Descripcion, bool Activo, DateTimeOffset FechaCreacion);

    private sealed record OrganizacionIdResponse(int Id);

    private async Task<HttpClient> CrearClientePlataformaAsync()
    {
        var token = await _fixture.ObtenerTokenAccesoAsync();
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    private HttpClient CrearClienteOrganizacion(int organizacionId)
    {
        var client = _fixture.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue(
            "Bearer", _fixture.CrearTokenOrganizacion(organizacionId));
        return client;
    }

    private static async Task<int> CrearOrganizacionAsync(HttpClient plataforma)
    {
        var response = await plataforma.PostAsJsonAsync(
            "/api/platform/organizaciones",
            new OrganizacionRequest(NuevoRuc(), "Óptica de Prueba S.A.C.", "Av. Prueba 123", null, null));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<OrganizacionIdResponse>())!.Id;
    }

    private static async Task<int> CrearCatalogoAsync(
        HttpClient client, string ruta, object solicitud)
    {
        var response = await client.PostAsJsonAsync(ruta, solicitud);
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private static async Task<int> CrearFamiliaAsync(
        HttpClient plataforma, bool activo = true)
    {
        var id = await CrearCatalogoAsync(
            plataforma, "/api/familias",
            new { nombre = NuevoTexto("Familia"), descripcion = (string?)null });

        if (!activo)
        {
            var respuesta = await plataforma.PatchAsync($"/api/familias/{id}/desactivar", null);
            respuesta.EnsureSuccessStatusCode();
        }

        return id;
    }

    private static async Task<int> CrearDisenoLunaAsync(HttpClient plataforma) =>
        await CrearCatalogoAsync(
            plataforma, "/api/disenos-luna",
            new { nombre = NuevoTexto("DisenoLuna"), descripcion = (string?)null });

    private static async Task<int> CrearFocalidadAsync(HttpClient plataforma) =>
        await CrearCatalogoAsync(
            plataforma, "/api/focalidades-luna",
            new { nombre = NuevoTexto("Focalidad"), descripcion = (string?)null });

    private static async Task<int> CrearTecnologiaAsync(HttpClient plataforma) =>
        await CrearCatalogoAsync(
            plataforma, "/api/tecnologias-luna",
            new { nombre = NuevoTexto("Tecnologia"), descripcion = (string?)null });

    private static async Task<int> CrearMaterialAsync(HttpClient plataforma) =>
        await CrearCatalogoAsync(
            plataforma, "/api/materiales-luna",
            new { nombre = NuevoTexto("Material"), descripcion = (string?)null });

    private static async Task<int> CrearIndiceAsync(HttpClient plataforma) =>
        await CrearCatalogoAsync(
            plataforma, "/api/indices-refraccion",
            new { nombre = NuevoTexto("Indice"), descripcion = (string?)null });

    private static async Task<int> CrearTratamientoAsync(HttpClient plataforma) =>
        await CrearCatalogoAsync(
            plataforma, "/api/tratamientos-luna",
            new { nombre = NuevoTexto("Tratamiento"), descripcion = (string?)null });

    private static async Task<int> CrearMarcaAsync(HttpClient plataforma) =>
        await CrearCatalogoAsync(
            plataforma, "/api/marcas-montura",
            new { nombre = NuevoTexto("Marca") });

    private static async Task<int> CrearModeloAsync(HttpClient plataforma, int marcaId) =>
        await CrearCatalogoAsync(
            plataforma, "/api/modelos-montura",
            new { nombre = NuevoTexto("Modelo"), marcaId });

    private static async Task<int> CrearDisenoMonturaAsync(HttpClient plataforma) =>
        await CrearCatalogoAsync(
            plataforma, "/api/disenos-montura",
            new { descripcion = NuevoTexto("DisenoMontura") });

    private static async Task<int> CrearTipoUsoAsync(HttpClient plataforma) =>
        await CrearCatalogoAsync(
            plataforma, "/api/tipos-uso",
            new { nombre = NuevoTexto("TipoUso") });

    private static async Task<int> CrearProveedorAsync(int organizacionId, HttpClient orgClient)
    {
        var response = await orgClient.PostAsJsonAsync(
            $"/api/organizaciones/{organizacionId}/proveedores",
            new CrearProveedorRequest(
                NuevoRuc(), "Proveedor de Prueba", null, null, null, null, null));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private static async Task<int> CrearLaboratorioAsync(
        HttpClient plataforma, int proveedorId)
    {
        var response = await plataforma.PostAsJsonAsync(
            "/api/laboratorios", new CrearLaboratorioRequest(proveedorId));
        response.EnsureSuccessStatusCode();

        return (await response.Content.ReadFromJsonAsync<IdResponse>())!.Id;
    }

    private sealed record DatosLuna(
        int FamiliaId, int LaboratorioId, int FocalidadId, int DisenoLunaId,
        int TecnologiaId, int MaterialId, int IndiceId, int TratamientoId);

    private static async Task<DatosLuna> PrepararLunaAsync(
        HttpClient plataforma, int organizacionId, HttpClient orgClient)
    {
        return new DatosLuna(
            await CrearFamiliaAsync(plataforma),
            await CrearLaboratorioAsync(
                plataforma, await CrearProveedorAsync(organizacionId, orgClient)),
            await CrearFocalidadAsync(plataforma),
            await CrearDisenoLunaAsync(plataforma),
            await CrearTecnologiaAsync(plataforma),
            await CrearMaterialAsync(plataforma),
            await CrearIndiceAsync(plataforma),
            await CrearTratamientoAsync(plataforma));
    }

    private static RegistrarLunaDto SolicitudLuna(
        DatosLuna datos, string codigo) => new(
            codigo, "Luna de prueba", datos.FamiliaId, datos.LaboratorioId,
            datos.FocalidadId, datos.DisenoLunaId, datos.TecnologiaId,
            datos.MaterialId, datos.IndiceId, datos.TratamientoId,
            50m, 100m, true);

    [PostgresFact]
    public async Task Post_Luna_CreaProductoAtributoYAsociacion()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var datos = await PrepararLunaAsync(plataforma, organizacionId, orgClient);
        var codigo = NuevoTexto("LUNA");

        var response = await orgClient.PostAsJsonAsync(
            "/api/productos/lunas", SolicitudLuna(datos, codigo));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var producto = await response.Content.ReadFromJsonAsync<ProductoResponse>();
        Assert.NotNull(producto);
        Assert.Equal(codigo, producto!.Codigo);

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var entidad = await db.Productos.SingleAsync(p => p.Id == producto.Id);
        Assert.Equal(organizacionId, entidad.IdOrganizacionCreadora);
        Assert.True(entidad.Activo);

        var atributo = await db.AtributosLuna.SingleAsync(a => a.ProductoId == producto.Id);
        Assert.Equal(datos.FocalidadId, atributo.FocalidadId);
        Assert.Equal(datos.DisenoLunaId, atributo.DisenoLunaId);
        Assert.Equal(datos.TecnologiaId, atributo.TecnologiaId);
        Assert.Equal(datos.MaterialId, atributo.MaterialId);
        Assert.Equal(datos.IndiceId, atributo.IndiceRefraccionId);
        Assert.Equal(datos.TratamientoId, atributo.TratamientoId);

        var asociacion = await db.OrganizacionProductos.SingleAsync(a => a.ProductoId == producto.Id);
        Assert.Equal(organizacionId, asociacion.OrganizacionId);
        Assert.Equal(50m, asociacion.PrecioCompra);
        Assert.Equal(100m, asociacion.PrecioVenta);
        Assert.True(asociacion.ManejaInventario);
    }

    [PostgresFact]
    public async Task Post_Montura_CreaProductoAtributoYAsociacion()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var familia = await CrearFamiliaAsync(plataforma);
        var marca = await CrearMarcaAsync(plataforma);
        var modelo = await CrearModeloAsync(plataforma, marca);
        var diseno = await CrearDisenoMonturaAsync(plataforma);
        var codigo = NuevoTexto("MON");

        var response = await orgClient.PostAsJsonAsync(
            "/api/productos/monturas",
            new RegistrarMonturaDto(
                codigo, "Montura de prueba", familia, modelo, diseno,
                "Negro", "Unisex", 40m, 90m, true, 53, 18, 143));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var producto = await response.Content.ReadFromJsonAsync<ProductoResponse>();

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var atributo = await db.AtributosMontura.SingleAsync(a => a.ProductoId == producto!.Id);

        Assert.Equal(modelo, atributo.ModeloId);
        Assert.Equal(diseno, atributo.DisenoId);
        Assert.Equal("Negro", atributo.Color);
        Assert.Equal("Unisex", atributo.Genero);
        Assert.Equal(53, atributo.Horizontal);
        Assert.Equal(18, atributo.Puente);
        Assert.Equal(143, atributo.Longitud);
    }

    [PostgresFact]
    public async Task Post_Montura_SinDimensiones_PersisteNull()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var familia = await CrearFamiliaAsync(plataforma);
        var marca = await CrearMarcaAsync(plataforma);
        var modelo = await CrearModeloAsync(plataforma, marca);
        var diseno = await CrearDisenoMonturaAsync(plataforma);
        var codigo = NuevoTexto("MON");

        var response = await orgClient.PostAsJsonAsync(
            "/api/productos/monturas",
            new RegistrarMonturaDto(
                codigo, "Montura sin medidas", familia, modelo, diseno,
                "Negro", "Unisex", 40m, 90m, true));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var producto = await response.Content.ReadFromJsonAsync<ProductoResponse>();

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var atributo = await db.AtributosMontura.SingleAsync(a => a.ProductoId == producto!.Id);

        Assert.Null(atributo.Horizontal);
        Assert.Null(atributo.Puente);
        Assert.Null(atributo.Longitud);
    }

    [PostgresFact]
    public async Task Post_Montura_ConDimensionesParciales_PersisteNullEnLasOmitidas()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var familia = await CrearFamiliaAsync(plataforma);
        var marca = await CrearMarcaAsync(plataforma);
        var modelo = await CrearModeloAsync(plataforma, marca);
        var diseno = await CrearDisenoMonturaAsync(plataforma);
        var codigo = NuevoTexto("MON");

        var response = await orgClient.PostAsJsonAsync(
            "/api/productos/monturas",
            new RegistrarMonturaDto(
                codigo, "Montura parcial", familia, modelo, diseno,
                "Negro", "Unisex", 40m, 90m, true, 53, null, 143));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var producto = await response.Content.ReadFromJsonAsync<ProductoResponse>();

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var atributo = await db.AtributosMontura.SingleAsync(a => a.ProductoId == producto!.Id);

        Assert.Equal(53, atributo.Horizontal);
        Assert.Null(atributo.Puente);
        Assert.Equal(143, atributo.Longitud);
    }

    [PostgresFact]
    public async Task Post_LenteContacto_CreaProductoAtributoYAsociacion()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var familia = await CrearFamiliaAsync(plataforma);
        var tipoUso = await CrearTipoUsoAsync(plataforma);
        var codigo = NuevoTexto("LC");

        var response = await orgClient.PostAsJsonAsync(
            "/api/productos/lentes-contacto",
            new RegistrarLenteContactoDto(codigo, "Lente de prueba", familia, tipoUso, 30m, 60m, true));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var producto = await response.Content.ReadFromJsonAsync<ProductoResponse>();

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var atributo = await db.AtributosLenteContacto.SingleAsync(a => a.ProductoId == producto!.Id);

        Assert.Equal(tipoUso, atributo.TipoUsoId);
    }

    [PostgresFact]
    public async Task Post_Accesorio_CreaProductoYAsociacionSinAtributos()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var familia = await CrearFamiliaAsync(plataforma);
        var codigo = NuevoTexto("ACC");

        var response = await orgClient.PostAsJsonAsync(
            "/api/productos/accesorios",
            new RegistrarAccesorioDto(codigo, "Accesorio de prueba", familia, 5m, 10m, false));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var producto = await response.Content.ReadFromJsonAsync<ProductoResponse>();

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await db.AtributosLuna.AnyAsync(a => a.ProductoId == producto!.Id));
        Assert.False(await db.AtributosMontura.AnyAsync(a => a.ProductoId == producto!.Id));
        Assert.False(await db.AtributosLenteContacto.AnyAsync(a => a.ProductoId == producto!.Id));
        Assert.True(await db.OrganizacionProductos.AnyAsync(a => a.ProductoId == producto!.Id));
    }

    [PostgresFact]
    public async Task Post_CodigoDuplicadoEnLaOrganizacion_Devuelve409()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var familia = await CrearFamiliaAsync(plataforma);
        var codigo = NuevoTexto("ACC");
        var solicitud = new RegistrarAccesorioDto(codigo, "Accesorio", familia, 5m, 10m, false);
        await orgClient.PostAsJsonAsync("/api/productos/accesorios", solicitud);

        var response = await orgClient.PostAsJsonAsync("/api/productos/accesorios", solicitud);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_MismoCodigoEnOtraOrganizacion_EsPermitido()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionA = await CrearOrganizacionAsync(plataforma);
        var organizacionB = await CrearOrganizacionAsync(plataforma);
        var familia = await CrearFamiliaAsync(plataforma);
        var codigo = NuevoTexto("ACC");
        var solicitud = new RegistrarAccesorioDto(codigo, "Accesorio", familia, 5m, 10m, false);

        var primera = await CrearClienteOrganizacion(organizacionA)
            .PostAsJsonAsync("/api/productos/accesorios", solicitud);
        var segunda = await CrearClienteOrganizacion(organizacionB)
            .PostAsJsonAsync("/api/productos/accesorios", solicitud);

        Assert.Equal(HttpStatusCode.Created, primera.StatusCode);
        Assert.Equal(HttpStatusCode.Created, segunda.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConFamiliaInexistente_Devuelve404()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);

        var response = await orgClient.PostAsJsonAsync(
            "/api/productos/accesorios",
            new RegistrarAccesorioDto(NuevoTexto("ACC"), "Accesorio", 99999999, 5m, 10m, false));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConFamiliaInactiva_Devuelve400()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var familia = await CrearFamiliaAsync(plataforma, activo: false);

        var response = await orgClient.PostAsJsonAsync(
            "/api/productos/accesorios",
            new RegistrarAccesorioDto(NuevoTexto("ACC"), "Accesorio", familia, 5m, 10m, false));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_ConReferenciaDeCatalogoInexistente_Devuelve404()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var datos = await PrepararLunaAsync(plataforma, organizacionId, orgClient);
        var solicitud = SolicitudLuna(datos, NuevoTexto("LUNA")) with { FocalidadId = 99999999 };

        var response = await orgClient.PostAsJsonAsync("/api/productos/lunas", solicitud);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_TokenDePlataforma_Devuelve403()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var familia = await CrearFamiliaAsync(plataforma);

        var response = await plataforma.PostAsJsonAsync(
            "/api/productos/accesorios",
            new RegistrarAccesorioDto(NuevoTexto("ACC"), "Accesorio", familia, 5m, 10m, false));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_SinToken_Devuelve401()
    {
        var client = _fixture.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/productos/accesorios",
            new RegistrarAccesorioDto(NuevoTexto("ACC"), "Accesorio", 1, 5m, 10m, false));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [PostgresFact]
    public async Task Post_Atomicidad_RevierteElProductoSiFallaUnAtributo()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var familia = await CrearFamiliaAsync(plataforma);
        var codigo = NuevoTexto("ATOM");

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var unidadDeTrabajo = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        await Assert.ThrowsAsync<DbUpdateException>(() =>
            unidadDeTrabajo.EjecutarEnTransaccionAsync(async ct =>
            {
                var producto = Producto.Crear(
                    codigo, "Producto atómico", familia, null, organizacionId, DateTimeOffset.UtcNow);
                db.Productos.Add(producto);
                await db.SaveChangesAsync(ct);

                db.AtributosLuna.Add(AtributoLuna.Crear(
                    producto.Id, 99999999, 1, 1, 1, 1, 1));
                await db.SaveChangesAsync(ct);
            }));

        using var verificacion = _fixture.Factory.Services.CreateScope();
        var dbVerificacion = verificacion.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(await dbVerificacion.Productos.AnyAsync(p => p.Codigo == codigo));
    }

    [PostgresFact]
    public async Task Post_CodigoGlobalYPrivadoPuedenCoincidir()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var organizacionId = await CrearOrganizacionAsync(plataforma);
        var orgClient = CrearClienteOrganizacion(organizacionId);
        var familia = await CrearFamiliaAsync(plataforma);
        var codigo = NuevoTexto("GLOBAL");

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Productos.Add(Producto.Crear(
            codigo, "Producto global", familia, null, null, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();

        var response = await orgClient.PostAsJsonAsync(
            "/api/productos/accesorios",
            new RegistrarAccesorioDto(codigo, "Accesorio privado", familia, 5m, 10m, false));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [PostgresFact]
    public async Task UnicidadGlobalDeCodigo_EstaEnPostgres()
    {
        var plataforma = await CrearClientePlataformaAsync();
        var familia = await CrearFamiliaAsync(plataforma);
        var codigo = NuevoTexto("GLOBAL");

        using var scope = _fixture.Factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Productos.Add(Producto.Crear(
            codigo, "Global A", familia, null, null, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();

        db.Productos.Add(Producto.Crear(
            codigo, "Global B", familia, null, null, DateTimeOffset.UtcNow));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
    }
}
