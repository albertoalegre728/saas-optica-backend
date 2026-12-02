using Optica.Application.Common.Exceptions;
using Optica.Application.Ventas;
using Optica.Application.Ventas.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class VentaServiceTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 8, 0, 0, TimeSpan.Zero);

    private readonly VentaRepositorioFake _ventas = new();
    private readonly ClienteRepositorioFake _clientes = new();
    private readonly TrabajadorRepositorioFake _trabajadores = new();
    private readonly ProductoRepositorioFake _productos = new();
    private readonly SesionCajaRepositorioFake _sesiones = new();
    private readonly CorrelativoVentaRepositorioFake _correlativos = new();
    private readonly MotivoAnulacionVentaRepositorioFake _motivos = new();
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly UsuarioTiendaRepositorioFake _usuarioTiendas = new();
    private readonly UnitOfWorkFake _unitOfWork = new();
    private readonly UsuarioContextFake _contexto = new();
    private readonly VentaService _servicio;

    private int _siguienteTienda;
    private int _siguienteProducto;

    public VentaServiceTests()
    {
        _contexto.UsuarioId = 10;
        _contexto.OrganizacionId = 1;
        _servicio = new VentaService(
            _ventas,
            _clientes,
            _trabajadores,
            _productos,
            _sesiones,
            _correlativos,
            _motivos,
            _tiendas,
            _usuarioTiendas,
            _contexto,
            _unitOfWork);
    }

    private Tienda SembrarTienda(int organizacionId = 1)
    {
        _siguienteTienda++;
        var tienda = Tienda.Crear(
            organizacionId, $"Tienda {_siguienteTienda}", "Dirección", null, null, Fecha);
        _tiendas.Sembrar(tienda);
        _usuarioTiendas.Sembrar(UsuarioTienda.Crear(
            organizacionId, 10, tienda.Id, Fecha));
        _contexto.TiendaId = tienda.Id;
        return tienda;
    }

    private Cliente SembrarCliente(int organizacionId = 1)
    {
        var cliente = Cliente.Crear(
            organizacionId,
            TipoCliente.PERSONA_NATURAL,
            TipoDocumento.DNI,
            "12345678",
            "Juan",
            "Pérez",
            "Gómez",
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            null,
            Fecha);
        _clientes.Sembrar(cliente);
        return cliente;
    }

    private Trabajador SembrarTrabajador(int organizacionId = 1, bool activo = true)
    {
        var trabajador = Trabajador.Crear(
            organizacionId,
            TipoDocumentoTrabajador.DNI,
            "12345678",
            "Juan",
            "Pérez",
            "Gómez",
            null,
            null,
            null,
            null,
            null,
            "Vendedor",
            null,
            new DateOnly(2024, 1, 1),
            Fecha);

        if (!activo)
        {
            trabajador.Desactivar(new DateOnly(2026, 1, 1));
        }

        _trabajadores.Sembrar(trabajador);
        return trabajador;
    }

    private Producto SembrarProducto(int organizacionId = 1, decimal costo = 50m)
    {
        _siguienteProducto++;
        var producto = Producto.Crear(
            $"P-{_siguienteProducto}", $"Producto {_siguienteProducto}",
            1, null, organizacionId, Fecha);
        _productos.SembrarDisponible(organizacionId, producto, costo);
        return producto;
    }

    private SesionCaja SembrarSesion(Tienda tienda, Trabajador trabajador)
    {
        var sesion = SesionCaja.Abrir(
            tienda.Id, trabajador.Id, 10, 100m, null, Fecha);
        _sesiones.Sembrar(sesion);
        return sesion;
    }

    private CorrelativoVenta SembrarCorrelativo(Tienda tienda, long numeroInicial = 100)
    {
        var correlativo = CorrelativoVenta.Crear(
            tienda.Id, "V001", numeroInicial, Fecha);
        _correlativos.Sembrar(correlativo);
        return correlativo;
    }

    private MotivoAnulacionVenta SembrarMotivo(bool activo = true)
    {
        var motivo = MotivoAnulacionVenta.Crear("Error de cobro", Fecha);

        if (!activo)
        {
            motivo.Desactivar();
        }

        _motivos.Sembrar(motivo);
        return motivo;
    }

    private static RegistrarVentaDto Solicitud(
        Cliente cliente, Trabajador trabajador, Producto producto,
        int cantidad = 2, decimal precio = 100m, decimal descuento = 10m,
        string descripcion = "Montura de prueba")
    {
        return new RegistrarVentaDto(
            cliente.Id, trabajador.Id, null, "Venta de prueba",
            new[]
            {
                new DetalleVentaRequestDto(
                    producto.Id, descripcion, cantidad, precio, descuento)
            });
    }

    [Fact]
    public async Task Registrar_ConDatosValidos_CreaVentaYCalculaImportes()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        var sesion = SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);

        var dto = await _servicio.RegistrarAsync(
            Solicitud(cliente, trabajador, producto));

        Assert.Equal("V001", dto.Serie);
        Assert.Equal(100, dto.Numero);
        Assert.Equal(190m, dto.Total);
        Assert.Equal(EstadoOrden.Pendiente, dto.EstadoOrden);
        Assert.True(dto.Activo);
        Assert.Equal(sesion.Id, dto.SesionCajaId);
        Assert.Equal(tienda.Id, dto.TiendaId);
        var detalle = Assert.Single(dto.Detalles);
        Assert.Equal("Montura de prueba", detalle.Descripcion);
        Assert.Equal(190m, detalle.Importe);
        Assert.Equal(90m, detalle.Utilidad);
        Assert.Equal(50m, detalle.PrecioCostoUnitario);
        Assert.True(_unitOfWork.CommitLlamado);
    }

    [Fact]
    public async Task Registrar_ConClienteDeOtraOrganizacion_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente(organizacionId: 2);
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.RegistrarAsync(Solicitud(cliente, trabajador, producto)));
    }

    [Fact]
    public async Task Registrar_ConTrabajadorDeOtraOrganizacion_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador(organizacionId: 2);
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.RegistrarAsync(Solicitud(cliente, trabajador, producto)));
    }

    [Fact]
    public async Task Registrar_ConProductoDeOtraOrganizacion_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto(organizacionId: 2);
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);

        await Assert.ThrowsAsync<AccesoDenegadoException>(
            () => _servicio.RegistrarAsync(Solicitud(cliente, trabajador, producto)));
    }

    [Fact]
    public async Task Registrar_SinSesionDeCaja_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarCorrelativo(tienda);

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.RegistrarAsync(Solicitud(cliente, trabajador, producto)));
    }

    [Fact]
    public async Task Registrar_SinCorrelativo_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);

        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.RegistrarAsync(Solicitud(cliente, trabajador, producto)));
    }

    [Fact]
    public async Task Registrar_ConCorrelativoInactivo_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        var correlativo = SembrarCorrelativo(tienda);
        correlativo.Desactivar();

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.RegistrarAsync(Solicitud(cliente, trabajador, producto)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task Registrar_ConCantidadInvalida_LanzaReglaDeDominioException(int cantidad)
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarAsync(
                Solicitud(cliente, trabajador, producto, cantidad: cantidad)));
    }

    [Fact]
    public async Task Registrar_ConDescuentoMayorAlBruto_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarAsync(
                Solicitud(cliente, trabajador, producto, precio: 10m, descuento: 21m)));
    }

    [Fact]
    public async Task CambiarEstado_ActualizaLaOrden()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);
        var venta = await _servicio.RegistrarAsync(
            Solicitud(cliente, trabajador, producto));

        var dto = await _servicio.CambiarEstadoAsync(
            venta.Id, new ActualizarEstadoOrdenDto(EstadoOrden.Preparado));

        Assert.Equal(EstadoOrden.Preparado, dto.EstadoOrden);
    }

    [Fact]
    public async Task Anular_ConMotivoDeCatalogo_DesactivaYRegistraMotivo()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);
        var motivo = SembrarMotivo();
        var venta = await _servicio.RegistrarAsync(
            Solicitud(cliente, trabajador, producto));

        var dto = await _servicio.AnularAsync(
            venta.Id, new AnularVentaDto(motivo.Id, null));

        Assert.False(dto.Activo);
        Assert.Equal(motivo.Id, dto.MotivoAnulacionVentaId);
        Assert.Null(dto.MotivoAnulacionOtro);
    }

    [Fact]
    public async Task Anular_ConMotivoOtro_DesactivaYRegistraTexto()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);
        var venta = await _servicio.RegistrarAsync(
            Solicitud(cliente, trabajador, producto));

        var dto = await _servicio.AnularAsync(
            venta.Id, new AnularVentaDto(null, "  Error del cliente  "));

        Assert.False(dto.Activo);
        Assert.Null(dto.MotivoAnulacionVentaId);
        Assert.Equal("Error del cliente", dto.MotivoAnulacionOtro);
    }

    [Fact]
    public async Task Anular_SinMotivo_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);
        var venta = await _servicio.RegistrarAsync(
            Solicitud(cliente, trabajador, producto));

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.AnularAsync(venta.Id, new AnularVentaDto(null, null)));
    }

    [Fact]
    public async Task Anular_DosVeces_LanzaConflictoException()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);
        var motivo = SembrarMotivo();
        var venta = await _servicio.RegistrarAsync(
            Solicitud(cliente, trabajador, producto));
        await _servicio.AnularAsync(venta.Id, new AnularVentaDto(motivo.Id, null));

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.AnularAsync(
                venta.Id, new AnularVentaDto(null, "Otro motivo")));
    }

    [Fact]
    public async Task ListarYConsultar_RespetaAislamientoDeTienda()
    {
        var tienda = SembrarTienda();
        var cliente = SembrarCliente();
        var trabajador = SembrarTrabajador();
        var producto = SembrarProducto();
        SembrarSesion(tienda, trabajador);
        SembrarCorrelativo(tienda);
        var venta = await _servicio.RegistrarAsync(
            Solicitud(cliente, trabajador, producto));

        Assert.Single(await _servicio.ListarAsync(null, null, null, null, null, null, null));

        _contexto.UsuarioId = 11;

        Assert.Empty(await _servicio.ListarAsync(null, null, null, null, null, null, null));
        await Assert.ThrowsAsync<NoEncontradoException>(
            () => _servicio.ObtenerAsync(venta.Id));
    }
}
