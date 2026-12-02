using Optica.Application.Common.Exceptions;
using Optica.Application.Laboratorios;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class LaboratorioServiceTests
{
    private readonly LaboratorioRepositorioFake _laboratorios = new();
    private readonly ProveedorRepositorioFake _proveedores = new();
    private readonly LaboratorioService _servicio;

    private int _contador;

    public LaboratorioServiceTests()
    {
        _servicio = new LaboratorioService(_laboratorios, _proveedores);
    }

    private Proveedor SembrarProveedor(bool activo = true)
    {
        _contador++;
        var proveedor = Proveedor.Crear(
            (20000000000 + _contador).ToString("D11"), $"PROVEEDOR {_contador}", null, null, null, null, null, DateTimeOffset.UtcNow);

        if (!activo)
        {
            proveedor.Desactivar();
        }

        _proveedores.Sembrar(proveedor);
        return proveedor;
    }

    [Fact]
    public async Task Crear_ConProveedorExistenteActivo_RegistraActivoYProyectaDatos()
    {
        var proveedor = SembrarProveedor();

        var dto = await _servicio.CrearAsync(proveedor.Id);

        Assert.True(dto.Id > 0);
        Assert.Equal(proveedor.Id, dto.ProveedorId);
        Assert.Equal(proveedor.RazonSocial, dto.RazonSocial);
        Assert.Equal(proveedor.Ruc, dto.Ruc);
        Assert.True(dto.Activo);
    }

    [Fact]
    public async Task Crear_ConProveedorInexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.CrearAsync(999));
    }

    [Fact]
    public async Task Crear_ConProveedorInactivo_LanzaReglaDeDominioException()
    {
        var proveedor = SembrarProveedor(activo: false);

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.CrearAsync(proveedor.Id));
    }

    [Fact]
    public async Task Crear_ProveedorYaRegistrado_LanzaConflictoException()
    {
        var proveedor = SembrarProveedor();
        await _servicio.CrearAsync(proveedor.Id);

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(proveedor.Id));
    }

    [Fact]
    public async Task Crear_CuandoLaPersistenciaDetectaConflicto_LanzaConflictoException()
    {
        var proveedor = SembrarProveedor();
        _laboratorios.SimularConflictoDeUnicidadAlGuardar = true;

        await Assert.ThrowsAsync<ConflictoException>(() => _servicio.CrearAsync(proveedor.Id));
    }

    [Fact]
    public async Task Listar_FiltraPorEstado()
    {
        var proveedorA = SembrarProveedor();
        var proveedorB = SembrarProveedor();
        await _servicio.CrearAsync(proveedorA.Id);
        var segundo = await _servicio.CrearAsync(proveedorB.Id);
        await _servicio.DesactivarAsync(segundo.Id);

        Assert.Single(await _servicio.ListarAsync(true));
        var inactivos = await _servicio.ListarAsync(false);
        Assert.Single(inactivos);
        Assert.Equal(segundo.Id, inactivos[0].Id);
        Assert.Equal(2, (await _servicio.ListarAsync(null)).Count);
    }

    [Fact]
    public async Task Obtener_Existente_DevuelveDto()
    {
        var proveedor = SembrarProveedor();
        var creado = await _servicio.CrearAsync(proveedor.Id);

        var dto = await _servicio.ObtenerAsync(creado.Id);

        Assert.Equal(creado.Id, dto.Id);
        Assert.Equal(proveedor.RazonSocial, dto.RazonSocial);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(999));
    }

    [Fact]
    public async Task Desactivar_MarcaInactivoSinAfectarAlProveedor()
    {
        var proveedor = SembrarProveedor();
        var creado = await _servicio.CrearAsync(proveedor.Id);

        await _servicio.DesactivarAsync(creado.Id);

        Assert.False((await _servicio.ObtenerAsync(creado.Id)).Activo);
        Assert.True(_proveedores.Todos.Single().Activo);
    }

    [Fact]
    public async Task Reactivar_ConProveedorActivo_MarcaActivo()
    {
        var proveedor = SembrarProveedor();
        var creado = await _servicio.CrearAsync(proveedor.Id);
        await _servicio.DesactivarAsync(creado.Id);

        await _servicio.ReactivarAsync(creado.Id);

        Assert.True((await _servicio.ObtenerAsync(creado.Id)).Activo);
    }

    [Fact]
    public async Task Reactivar_ConProveedorInactivo_LanzaReglaDeDominioException()
    {
        var proveedor = SembrarProveedor();
        var creado = await _servicio.CrearAsync(proveedor.Id);
        await _servicio.DesactivarAsync(creado.Id);
        proveedor.Desactivar();

        await Assert.ThrowsAsync<ReglaDeDominioException>(() => _servicio.ReactivarAsync(creado.Id));
    }
}
