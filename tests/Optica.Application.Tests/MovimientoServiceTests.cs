using Optica.Application.Common.Exceptions;
using Optica.Application.Movimientos;
using Optica.Application.Movimientos.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Tests;

public class MovimientoServiceTests
{
    private static readonly DateTimeOffset Fecha = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private readonly MovimientoRepositorioFake _movimientos = new();
    private readonly InventarioRepositorioFake _inventario = new();
    private readonly UnitOfWorkFake _unitOfWork = new();
    private readonly CausaMovimientoRepositorioFake _causas = new();
    private readonly TrabajadorRepositorioFake _trabajadores = new();
    private readonly ProductoRepositorioFake _productos = new();
    private readonly UbicacionInventarioRepositorioFake _ubicaciones = new();
    private readonly TiendaRepositorioFake _tiendas = new();
    private readonly UsuarioTiendaRepositorioFake _usuarioTiendas = new();
    private readonly UsuarioContextFake _contexto = new();
    private readonly MovimientoService _servicio;

    private int _siguienteTienda;
    private int _siguienteProducto;

    public MovimientoServiceTests()
    {
        _contexto.UsuarioId = 10;
        _contexto.OrganizacionId = 1;
        _servicio = new MovimientoService(
            _movimientos,
            _inventario,
            _unitOfWork,
            _causas,
            _trabajadores,
            _productos,
            _ubicaciones,
            _tiendas,
            _usuarioTiendas,
            _contexto);
    }

    private Tienda SembrarTienda(int organizacionId = 1)
    {
        _siguienteTienda++;
        var tienda = Tienda.Crear(
            organizacionId, $"Tienda {_siguienteTienda}", "Dirección", null, null, Fecha);
        _tiendas.Sembrar(tienda);
        return tienda;
    }

    private UbicacionInventario SembrarUbicacion(Tienda tienda, bool activa = true)
    {
        var ubicacion = UbicacionInventario.Crear(tienda.Id, $"ESTANTE {_siguienteTienda}", Fecha);

        if (!activa)
        {
            ubicacion.Desactivar();
        }

        _ubicaciones.Sembrar(ubicacion);
        return ubicacion;
    }

    private void Asignar(int organizacionId, int usuarioId, int tiendaId)
    {
        _usuarioTiendas.Sembrar(UsuarioTienda.Crear(
            organizacionId, usuarioId, tiendaId, Fecha));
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

    private CausaMovimiento SembrarCausa(bool activa = true)
    {
        var causa = CausaMovimiento.Crear($"CAUSA {Guid.NewGuid():N}");

        if (!activa)
        {
            causa.Desactivar();
        }

        _causas.Sembrar(causa);
        return causa;
    }

    private Producto SembrarProducto(int organizacionId = 1)
    {
        _siguienteProducto++;
        var producto = Producto.Crear(
            $"P-{_siguienteProducto}", $"Producto {_siguienteProducto}",
            1, null, organizacionId, Fecha);
        _productos.SembrarDisponible(organizacionId, producto);
        return producto;
    }

    private static RegistrarIngresoDto Ingreso(
        int causaId, int trabajadorId, int ubicacionId, int productoId,
        int cantidad = 10, decimal precioCompra = 50m, decimal precioVenta = 100m)
    {
        return new RegistrarIngresoDto(
            causaId, trabajadorId, null, null, null, ubicacionId,
            new[] { new DetalleMovimientoDto(productoId, cantidad, precioCompra, precioVenta) });
    }

    private static RegistrarSalidaDto Salida(
        int causaId, int trabajadorId, int ubicacionId, int productoId,
        int cantidad = 5, decimal precioCompra = 50m, decimal precioVenta = 100m)
    {
        return new RegistrarSalidaDto(
            causaId, trabajadorId, null, null, null, ubicacionId,
            new[] { new DetalleMovimientoDto(productoId, cantidad, precioCompra, precioVenta) });
    }

    private static RegistrarTransferenciaDto Transferencia(
        int causaId, int trabajadorId, int origenId, int destinoId,
        int productoId, int cantidad = 3)
    {
        return new RegistrarTransferenciaDto(
            causaId, trabajadorId, null, null, null, origenId, destinoId,
            new[] { new DetalleMovimientoDto(productoId, cantidad, 50m, 100m) });
    }

    [Fact]
    public async Task Ingreso_IncrementaStockYCreaDetalleEntrada()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();

        var dto = await _servicio.RegistrarIngresoAsync(
            Ingreso(causa.Id, trabajador.Id, ubicacion.Id, producto.Id, cantidad: 12));

        Assert.Equal(TipoMovimiento.INGRESO, dto.TipoMovimiento);
        Assert.Equal(1, dto.OrganizacionId);
        Assert.Equal(10, dto.UsuarioId);
        var detalle = Assert.Single(dto.Detalles);
        Assert.Equal(SentidoMovimiento.ENTRADA, detalle.Sentido);
        Assert.Equal(12, detalle.Cantidad);
        Assert.Equal(50m, detalle.PrecioCompra);
        Assert.Equal(100m, detalle.PrecioVenta);
        Assert.Equal(12, _inventario.ObtenerCantidad(1, producto.Id, ubicacion.Id));
        Assert.True(_unitOfWork.CommitLlamado);
    }

    [Fact]
    public async Task Salida_DescuentaStock()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();
        await _servicio.RegistrarIngresoAsync(
            Ingreso(causa.Id, trabajador.Id, ubicacion.Id, producto.Id, cantidad: 10));

        var dto = await _servicio.RegistrarSalidaAsync(
            Salida(causa.Id, trabajador.Id, ubicacion.Id, producto.Id, cantidad: 4));

        Assert.Equal(TipoMovimiento.SALIDA, dto.TipoMovimiento);
        Assert.Equal(SentidoMovimiento.SALIDA, dto.Detalles.Single().Sentido);
        Assert.Equal(6, _inventario.ObtenerCantidad(1, producto.Id, ubicacion.Id));
    }

    [Fact]
    public async Task Salida_SinStockSuficiente_RevierteYNoCreaMovimiento()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();
        var snapshot = _inventario.Snapshot();
        _unitOfWork.AlFallar = () =>
        {
            _movimientos.Limpiar();
            _inventario.Restaurar(snapshot);
        };

        await Assert.ThrowsAsync<ConflictoException>(
            () => _servicio.RegistrarSalidaAsync(
                Salida(causa.Id, trabajador.Id, ubicacion.Id, producto.Id, cantidad: 1)));

        Assert.Empty(_movimientos.Movimientos);
        Assert.Equal(0, _inventario.ObtenerCantidad(1, producto.Id, ubicacion.Id));
        Assert.True(_unitOfWork.RollbackLlamado);
    }

    [Fact]
    public async Task Salida_MultilineaConUnaSinStock_RevierteTodo()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var productoA = SembrarProducto();
        var productoB = SembrarProducto();
        await _servicio.RegistrarIngresoAsync(
            new RegistrarIngresoDto(
                causa.Id, trabajador.Id, null, null, null, ubicacion.Id,
                new[]
                {
                    new DetalleMovimientoDto(productoA.Id, 10, 50m, 100m),
                    new DetalleMovimientoDto(productoB.Id, 1, 50m, 100m)
                }));

        var snapshot = _inventario.Snapshot();
        _unitOfWork.AlFallar = () =>
        {
            _movimientos.Limpiar();
            _inventario.Restaurar(snapshot);
        };

        await Assert.ThrowsAsync<ConflictoException>(() =>
            _servicio.RegistrarSalidaAsync(new RegistrarSalidaDto(
                causa.Id, trabajador.Id, null, null, null, ubicacion.Id,
                new[]
                {
                    new DetalleMovimientoDto(productoA.Id, 5, 50m, 100m),
                    new DetalleMovimientoDto(productoB.Id, 5, 50m, 100m)
                })));

        Assert.Equal(10, _inventario.ObtenerCantidad(1, productoA.Id, ubicacion.Id));
        Assert.Equal(1, _inventario.ObtenerCantidad(1, productoB.Id, ubicacion.Id));
    }

    [Fact]
    public async Task Transferencia_DescuentaOrigenEIncrementaDestino()
    {
        var tienda = SembrarTienda();
        var origen = SembrarUbicacion(tienda);
        var destino = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();
        await _servicio.RegistrarIngresoAsync(
            Ingreso(causa.Id, trabajador.Id, origen.Id, producto.Id, cantidad: 10));

        var dto = await _servicio.RegistrarTransferenciaAsync(
            Transferencia(causa.Id, trabajador.Id, origen.Id, destino.Id, producto.Id, 3));

        Assert.Equal(TipoMovimiento.TRANSFERENCIA, dto.TipoMovimiento);
        Assert.Equal(2, dto.Detalles.Count);
        Assert.Contains(dto.Detalles, d => d.Sentido == SentidoMovimiento.SALIDA && d.UbicacionId == origen.Id);
        Assert.Contains(dto.Detalles, d => d.Sentido == SentidoMovimiento.ENTRADA && d.UbicacionId == destino.Id);
        Assert.Equal(7, _inventario.ObtenerCantidad(1, producto.Id, origen.Id));
        Assert.Equal(3, _inventario.ObtenerCantidad(1, producto.Id, destino.Id));
    }

    [Fact]
    public async Task Transferencia_EntreTiendasDeLaMismaOrganizacion_EsPermitida()
    {
        var tiendaA = SembrarTienda();
        var tiendaB = SembrarTienda();
        var origen = SembrarUbicacion(tiendaA);
        var destino = SembrarUbicacion(tiendaB);
        Asignar(1, 10, tiendaA.Id);
        Asignar(1, 10, tiendaB.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();
        await _servicio.RegistrarIngresoAsync(
            Ingreso(causa.Id, trabajador.Id, origen.Id, producto.Id, cantidad: 5));

        await _servicio.RegistrarTransferenciaAsync(
            Transferencia(causa.Id, trabajador.Id, origen.Id, destino.Id, producto.Id, 2));

        Assert.Equal(3, _inventario.ObtenerCantidad(1, producto.Id, origen.Id));
        Assert.Equal(2, _inventario.ObtenerCantidad(1, producto.Id, destino.Id));
    }

    [Fact]
    public async Task Transferencia_ConMismaUbicacion_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();

        await Assert.ThrowsAsync<ReglaDeDominioException>(() =>
            _servicio.RegistrarTransferenciaAsync(
                Transferencia(causa.Id, trabajador.Id, ubicacion.Id, ubicacion.Id, producto.Id)));
    }

    [Fact]
    public async Task Transferencia_ConProductoDuplicado_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        var origen = SembrarUbicacion(tienda);
        var destino = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();
        var solicitud = new RegistrarTransferenciaDto(
            causa.Id, trabajador.Id, null, null, null, origen.Id, destino.Id,
            new[]
            {
                new DetalleMovimientoDto(producto.Id, 1, 50m, 100m),
                new DetalleMovimientoDto(producto.Id, 2, 50m, 100m)
            });

        await Assert.ThrowsAsync<ReglaDeDominioException>(
            () => _servicio.RegistrarTransferenciaAsync(solicitud));
    }

    [Fact]
    public async Task Registrar_ConCausaInactiva_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa(activa: false);
        var producto = SembrarProducto();

        await Assert.ThrowsAsync<ReglaDeDominioException>(() =>
            _servicio.RegistrarIngresoAsync(
                Ingreso(causa.Id, trabajador.Id, ubicacion.Id, producto.Id)));
    }

    [Fact]
    public async Task Registrar_ConTrabajadorInexistente_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var causa = SembrarCausa();
        var producto = SembrarProducto();

        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _servicio.RegistrarIngresoAsync(
                Ingreso(causa.Id, 999, ubicacion.Id, producto.Id)));
    }

    [Fact]
    public async Task Registrar_ConUbicacionNoAsignada_LanzaAccesoDenegadoException()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();

        await Assert.ThrowsAsync<AccesoDenegadoException>(() =>
            _servicio.RegistrarIngresoAsync(
                Ingreso(causa.Id, trabajador.Id, ubicacion.Id, producto.Id)));
    }

    [Fact]
    public async Task Registrar_ConProductoNoDisponible_LanzaNoEncontradoException()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();

        await Assert.ThrowsAsync<NoEncontradoException>(() =>
            _servicio.RegistrarIngresoAsync(
                Ingreso(causa.Id, trabajador.Id, ubicacion.Id, 999)));
    }

    [Fact]
    public async Task Registrar_ConDocumentoOrigenParcial_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();
        var solicitud = Ingreso(causa.Id, trabajador.Id, ubicacion.Id, producto.Id)
            with { DocumentoOrigenTipo = "VENTA" };

        await Assert.ThrowsAsync<ReglaDeDominioException>(() =>
            _servicio.RegistrarIngresoAsync(solicitud));
    }

    [Fact]
    public async Task Registrar_ConCantidadInvalida_LanzaReglaDeDominioException()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();

        await Assert.ThrowsAsync<ReglaDeDominioException>(() =>
            _servicio.RegistrarIngresoAsync(
                Ingreso(causa.Id, trabajador.Id, ubicacion.Id, producto.Id, cantidad: 0)));
    }

    [Fact]
    public async Task ObtenerYListar_DevuelvenElMovimientoConDetalles()
    {
        var tienda = SembrarTienda();
        var ubicacion = SembrarUbicacion(tienda);
        Asignar(1, 10, tienda.Id);
        var trabajador = SembrarTrabajador();
        var causa = SembrarCausa();
        var producto = SembrarProducto();
        var creado = await _servicio.RegistrarIngresoAsync(
            Ingreso(causa.Id, trabajador.Id, ubicacion.Id, producto.Id));

        var obtenido = await _servicio.ObtenerAsync(creado.Id);
        Assert.Equal(creado.Id, obtenido.Id);
        Assert.Single(obtenido.Detalles);

        var listado = await _servicio.ListarAsync(null, null, null, null);
        Assert.Single(listado);

        var porProducto = await _servicio.ListarAsync(producto.Id, null, null, null);
        Assert.Single(porProducto);

        var porUbicacion = await _servicio.ListarAsync(null, ubicacion.Id, null, null);
        Assert.Single(porUbicacion);

        var porProductoInexistente = await _servicio.ListarAsync(999, null, null, null);
        Assert.Empty(porProductoInexistente);
    }

    [Fact]
    public async Task Obtener_Inexistente_LanzaNoEncontradoException()
    {
        await Assert.ThrowsAsync<NoEncontradoException>(() => _servicio.ObtenerAsync(999));
    }
}
