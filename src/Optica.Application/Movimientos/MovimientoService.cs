using Optica.Application.Authentication;
using Optica.Application.CausasMovimiento;
using Optica.Application.Common;
using Optica.Application.Common.Exceptions;
using Optica.Application.Movimientos.DTOs;
using Optica.Application.Productos;
using Optica.Application.Tiendas;
using Optica.Application.Trabajadores;
using Optica.Application.UbicacionesInventario;
using Optica.Application.UsuarioTiendas;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Movimientos;

public class MovimientoService
{
    private readonly IMovimientoRepository _movimientos;
    private readonly IInventarioRepository _inventario;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICausaMovimientoRepository _causas;
    private readonly ITrabajadorRepository _trabajadores;
    private readonly IProductoRepository _productos;
    private readonly IUbicacionInventarioRepository _ubicaciones;
    private readonly ITiendaRepository _tiendas;
    private readonly IUsuarioTiendaRepository _usuarioTiendas;
    private readonly IUsuarioContext _contexto;

    public MovimientoService(
        IMovimientoRepository movimientos,
        IInventarioRepository inventario,
        IUnitOfWork unitOfWork,
        ICausaMovimientoRepository causas,
        ITrabajadorRepository trabajadores,
        IProductoRepository productos,
        IUbicacionInventarioRepository ubicaciones,
        ITiendaRepository tiendas,
        IUsuarioTiendaRepository usuarioTiendas,
        IUsuarioContext contexto)
    {
        _movimientos = movimientos;
        _inventario = inventario;
        _unitOfWork = unitOfWork;
        _causas = causas;
        _trabajadores = trabajadores;
        _productos = productos;
        _ubicaciones = ubicaciones;
        _tiendas = tiendas;
        _usuarioTiendas = usuarioTiendas;
        _contexto = contexto;
    }

    public async Task<MovimientoDto> RegistrarIngresoAsync(
        RegistrarIngresoDto solicitud, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        await ValidarCausaAsync(solicitud.CausaId, ct);
        await ValidarTrabajadorAsync(organizacionId, solicitud.TrabajadorId, ct);
        var ubicacion = await ValidarUbicacionAsync(
            organizacionId, usuarioId, solicitud.UbicacionId, ct);

        var especificaciones = await ConstruirDetallesAsync(
            organizacionId, solicitud.Detalles, ubicacion.Id, SentidoMovimiento.ENTRADA, ct);

        var movimiento = Movimiento.Crear(
            organizacionId,
            TipoMovimiento.INGRESO,
            solicitud.CausaId,
            solicitud.TrabajadorId,
            usuarioId,
            solicitud.DocumentoOrigenTipo,
            solicitud.DocumentoOrigenId,
            solicitud.Observacion,
            DateTimeOffset.UtcNow);

        var cambios = especificaciones
            .Select(e => new CambioInventario(e.ProductoId, e.UbicacionId, e.Cantidad))
            .ToList();

        return await RegistrarAsync(movimiento, especificaciones, cambios, ct);
    }

    public async Task<MovimientoDto> RegistrarSalidaAsync(
        RegistrarSalidaDto solicitud, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        await ValidarCausaAsync(solicitud.CausaId, ct);
        await ValidarTrabajadorAsync(organizacionId, solicitud.TrabajadorId, ct);
        var ubicacion = await ValidarUbicacionAsync(
            organizacionId, usuarioId, solicitud.UbicacionId, ct);

        var especificaciones = await ConstruirDetallesAsync(
            organizacionId, solicitud.Detalles, ubicacion.Id, SentidoMovimiento.SALIDA, ct);

        var movimiento = Movimiento.Crear(
            organizacionId,
            TipoMovimiento.SALIDA,
            solicitud.CausaId,
            solicitud.TrabajadorId,
            usuarioId,
            solicitud.DocumentoOrigenTipo,
            solicitud.DocumentoOrigenId,
            solicitud.Observacion,
            DateTimeOffset.UtcNow);

        var cambios = especificaciones
            .Select(e => new CambioInventario(e.ProductoId, e.UbicacionId, -e.Cantidad))
            .ToList();

        return await RegistrarAsync(movimiento, especificaciones, cambios, ct);
    }

    public async Task<MovimientoDto> RegistrarTransferenciaAsync(
        RegistrarTransferenciaDto solicitud, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        await ValidarCausaAsync(solicitud.CausaId, ct);
        await ValidarTrabajadorAsync(organizacionId, solicitud.TrabajadorId, ct);

        var origen = await ValidarUbicacionAsync(
            organizacionId, usuarioId, solicitud.UbicacionOrigenId, ct);
        var destino = await ValidarUbicacionAsync(
            organizacionId, usuarioId, solicitud.UbicacionDestinoId, ct);

        if (origen.Id == destino.Id)
        {
            throw new ReglaDeDominioException(
                "La ubicación de origen y destino deben ser diferentes.");
        }

        var especificaciones = new List<DetalleEspecificacion>();
        var cambios = new List<CambioInventario>();
        var productos = new HashSet<int>();

        if (solicitud.Detalles is null || solicitud.Detalles.Count == 0)
        {
            throw new ReglaDeDominioException("La transferencia debe tener al menos un detalle.");
        }

        foreach (var detalle in solicitud.Detalles)
        {
            await ValidarProductoAsync(organizacionId, detalle.ProductoId, ct);
            ValidarCantidadYPrecios(detalle);

            if (!productos.Add(detalle.ProductoId))
            {
                throw new ReglaDeDominioException(
                    "Un producto no puede repetirse en una transferencia.");
            }

            especificaciones.Add(new DetalleEspecificacion(
                detalle.ProductoId, origen.Id, SentidoMovimiento.SALIDA,
                detalle.Cantidad, detalle.PrecioCompra, detalle.PrecioVenta));

            especificaciones.Add(new DetalleEspecificacion(
                detalle.ProductoId, destino.Id, SentidoMovimiento.ENTRADA,
                detalle.Cantidad, detalle.PrecioCompra, detalle.PrecioVenta));

            cambios.Add(new CambioInventario(detalle.ProductoId, origen.Id, -detalle.Cantidad));
            cambios.Add(new CambioInventario(detalle.ProductoId, destino.Id, detalle.Cantidad));
        }

        var movimiento = Movimiento.Crear(
            organizacionId,
            TipoMovimiento.TRANSFERENCIA,
            solicitud.CausaId,
            solicitud.TrabajadorId,
            usuarioId,
            solicitud.DocumentoOrigenTipo,
            solicitud.DocumentoOrigenId,
            solicitud.Observacion,
            DateTimeOffset.UtcNow);

        return await RegistrarAsync(movimiento, especificaciones, cambios, ct);
    }

    public async Task<MovimientoDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var (organizacionId, _) = ObtenerContexto();
        var movimiento = await _movimientos.ObtenerAsync(organizacionId, id, ct)
            ?? throw new NoEncontradoException($"No se encontró el movimiento con id {id}.");

        return AMapear(movimiento);
    }

    public async Task<IReadOnlyList<MovimientoDto>> ListarAsync(
        int? productoId,
        int? ubicacionId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        CancellationToken ct = default)
    {
        var (organizacionId, _) = ObtenerContexto();

        var movimientos = await _movimientos.ListarAsync(
            organizacionId, productoId, ubicacionId, desde, hasta, ct);

        return movimientos.Select(AMapear).ToList();
    }

    private async Task<MovimientoDto> RegistrarAsync(
        Movimiento movimiento,
        IReadOnlyList<DetalleEspecificacion> especificaciones,
        IReadOnlyList<CambioInventario> cambios,
        CancellationToken ct)
    {
        var detalles = new List<MovimientoDetalle>();

        await _unitOfWork.EjecutarEnTransaccionAsync(async ct2 =>
        {
            await _movimientos.AgregarMovimientoAsync(movimiento, ct2);
            await _movimientos.GuardarCambiosAsync(ct2);

            foreach (var especificacion in especificaciones)
            {
                var detalle = MovimientoDetalle.Crear(
                    movimiento.Id,
                    especificacion.ProductoId,
                    especificacion.UbicacionId,
                    especificacion.Sentido,
                    especificacion.Cantidad,
                    especificacion.PrecioCompra,
                    especificacion.PrecioVenta);

                detalles.Add(detalle);
                await _movimientos.AgregarDetalleAsync(detalle, ct2);
            }

            await _movimientos.GuardarCambiosAsync(ct2);

            var cambiosAgrupados = cambios
                .GroupBy(c => new { c.ProductoId, c.UbicacionId })
                .Select(g => new CambioInventario(
                    g.Key.ProductoId, g.Key.UbicacionId, g.Sum(c => c.Delta)))
                .Where(c => c.Delta != 0)
                .OrderBy(c => c.UbicacionId)
                .ThenBy(c => c.ProductoId)
                .ToList();

            foreach (var cambio in cambiosAgrupados)
            {
                await _inventario.AsegurarFilaAsync(
                    movimiento.OrganizacionId, cambio.ProductoId, cambio.UbicacionId, ct2);
            }

            foreach (var cambio in cambiosAgrupados)
            {
                await _inventario.AplicarDeltaAsync(
                    movimiento.OrganizacionId, cambio.ProductoId, cambio.UbicacionId,
                    cambio.Delta, ct2);
            }
        }, ct);

        return AMapear(new MovimientoConDetalles(movimiento, detalles));
    }

    private async Task<List<DetalleEspecificacion>> ConstruirDetallesAsync(
        int organizacionId,
        IReadOnlyList<DetalleMovimientoDto>? detalles,
        int ubicacionId,
        SentidoMovimiento sentido,
        CancellationToken ct)
    {
        if (detalles is null || detalles.Count == 0)
        {
            throw new ReglaDeDominioException("El movimiento debe tener al menos un detalle.");
        }

        var especificaciones = new List<DetalleEspecificacion>();

        foreach (var detalle in detalles)
        {
            await ValidarProductoAsync(organizacionId, detalle.ProductoId, ct);
            ValidarCantidadYPrecios(detalle);

            especificaciones.Add(new DetalleEspecificacion(
                detalle.ProductoId, ubicacionId, sentido,
                detalle.Cantidad, detalle.PrecioCompra, detalle.PrecioVenta));
        }

        return especificaciones;
    }

    private static void ValidarCantidadYPrecios(DetalleMovimientoDto detalle)
    {
        if (detalle.Cantidad <= 0)
        {
            throw new ReglaDeDominioException("La cantidad debe ser un entero mayor que cero.");
        }

        if (detalle.PrecioCompra < 0 || detalle.PrecioVenta < 0)
        {
            throw new ReglaDeDominioException("Los precios históricos no pueden ser negativos.");
        }
    }

    private async Task ValidarCausaAsync(int causaId, CancellationToken ct)
    {
        var causa = await _causas.ObtenerPorIdAsync(causaId, ct)
            ?? throw new NoEncontradoException($"No se encontró la causa con id {causaId}.");

        if (!causa.Activo)
        {
            throw new ReglaDeDominioException("No se puede usar una causa inactiva.");
        }
    }

    private async Task ValidarTrabajadorAsync(
        int organizacionId, int trabajadorId, CancellationToken ct)
    {
        var trabajador = await _trabajadores.ObtenerPorIdAsync(organizacionId, trabajadorId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el trabajador con id {trabajadorId}.");

        if (!trabajador.Activo)
        {
            throw new ReglaDeDominioException("El trabajador responsable está inactivo.");
        }
    }

    private async Task<UbicacionInventario> ValidarUbicacionAsync(
        int organizacionId, int usuarioId, int ubicacionId, CancellationToken ct)
    {
        var ubicacion = await _ubicaciones.ObtenerPorIdAsync(ubicacionId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la ubicación de inventario con id {ubicacionId}.");

        if (!ubicacion.Activo)
        {
            throw new ReglaDeDominioException("La ubicación de inventario está inactiva.");
        }

        _ = await _tiendas.ObtenerPorIdAsync(organizacionId, ubicacion.TiendaId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la tienda de la ubicación {ubicacionId}.");

        if (!await _usuarioTiendas.ExisteAsync(
                organizacionId, usuarioId, ubicacion.TiendaId, ct))
        {
            throw new AccesoDenegadoException(
                "El usuario no tiene acceso a la tienda de la ubicación indicada.");
        }

        return ubicacion;
    }

    private async Task ValidarProductoAsync(
        int organizacionId, int productoId, CancellationToken ct)
    {
        _ = await _productos.ObtenerDisponibleEnOrganizacionAsync(organizacionId, productoId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró un producto disponible con id {productoId} en la organización.");
    }

    private (int OrganizacionId, int UsuarioId) ObtenerContexto()
    {
        var organizacionId = _contexto.OrganizacionId
            ?? throw new AccesoDenegadoException(
                "No se pudo determinar la organización autenticada.");

        var usuarioId = _contexto.UsuarioId
            ?? throw new AccesoDenegadoException(
                "No se pudo determinar el usuario autenticado.");

        return (organizacionId, usuarioId);
    }

    private static MovimientoDto AMapear(MovimientoConDetalles movimiento)
    {
        return new MovimientoDto(
            movimiento.Movimiento.Id,
            movimiento.Movimiento.OrganizacionId,
            movimiento.Movimiento.FechaHora,
            movimiento.Movimiento.TipoMovimiento,
            movimiento.Movimiento.CausaId,
            movimiento.Movimiento.TrabajadorId,
            movimiento.Movimiento.UsuarioId,
            movimiento.Movimiento.DocumentoOrigenTipo,
            movimiento.Movimiento.DocumentoOrigenId,
            movimiento.Movimiento.Observacion,
            movimiento.Detalles.Select(d => new MovimientoDetalleDto(
                d.Id,
                d.ProductoId,
                d.UbicacionId,
                d.Sentido,
                d.Cantidad,
                d.PrecioCompra,
                d.PrecioVenta)).ToList());
    }

    private sealed record DetalleEspecificacion(
        int ProductoId,
        int UbicacionId,
        SentidoMovimiento Sentido,
        int Cantidad,
        decimal PrecioCompra,
        decimal PrecioVenta);

    private sealed record CambioInventario(int ProductoId, int UbicacionId, int Delta);
}
