using Optica.Application.Authentication;
using Optica.Application.Clientes;
using Optica.Application.Common;
using Optica.Application.Common.Exceptions;
using Optica.Application.CorrelativosVenta;
using Optica.Application.MotivosAnulacionVenta;
using Optica.Application.Productos;
using Optica.Application.SesionesCaja;
using Optica.Application.Tiendas;
using Optica.Application.Trabajadores;
using Optica.Application.UsuarioTiendas;
using Optica.Application.Ventas.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Application.Ventas;

public class VentaService
{
    private readonly IVentaRepository _ventas;
    private readonly IClienteRepository _clientes;
    private readonly ITrabajadorRepository _trabajadores;
    private readonly IProductoRepository _productos;
    private readonly ISesionCajaRepository _sesiones;
    private readonly ICorrelativoVentaRepository _correlativos;
    private readonly IMotivoAnulacionVentaRepository _motivos;
    private readonly ITiendaRepository _tiendas;
    private readonly IUsuarioTiendaRepository _usuarioTiendas;
    private readonly IUsuarioContext _contexto;
    private readonly IUnitOfWork _unitOfWork;

    public VentaService(
        IVentaRepository ventas,
        IClienteRepository clientes,
        ITrabajadorRepository trabajadores,
        IProductoRepository productos,
        ISesionCajaRepository sesiones,
        ICorrelativoVentaRepository correlativos,
        IMotivoAnulacionVentaRepository motivos,
        ITiendaRepository tiendas,
        IUsuarioTiendaRepository usuarioTiendas,
        IUsuarioContext contexto,
        IUnitOfWork unitOfWork)
    {
        _ventas = ventas;
        _clientes = clientes;
        _trabajadores = trabajadores;
        _productos = productos;
        _sesiones = sesiones;
        _correlativos = correlativos;
        _motivos = motivos;
        _tiendas = tiendas;
        _usuarioTiendas = usuarioTiendas;
        _contexto = contexto;
        _unitOfWork = unitOfWork;
    }

    public async Task<VentaDto> RegistrarAsync(
        RegistrarVentaDto solicitud, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        var tiendaId = _contexto.TiendaId
            ?? throw new AccesoDenegadoException(
                "No se pudo determinar la tienda autenticada.");

        await AsegurarAccesoATiendaAsync(organizacionId, usuarioId, tiendaId, ct);

        var cliente = await _clientes.ObtenerPorIdGlobalAsync(solicitud.ClienteId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el cliente con id {solicitud.ClienteId}.");

        if (cliente.OrganizacionId != organizacionId)
        {
            throw new AccesoDenegadoException(
                "El cliente no pertenece a la organización autenticada.");
        }

        var trabajador = await _trabajadores.ObtenerPorIdGlobalAsync(
            solicitud.TrabajadorId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el trabajador con id {solicitud.TrabajadorId}.");

        if (trabajador.OrganizacionId != organizacionId)
        {
            throw new AccesoDenegadoException(
                "El trabajador no pertenece a la organización autenticada.");
        }

        if (!trabajador.Activo)
        {
            throw new ReglaDeDominioException("El trabajador responsable está inactivo.");
        }

        if (solicitud.Detalles is null || solicitud.Detalles.Count == 0)
        {
            throw new ReglaDeDominioException("La venta debe tener al menos un detalle.");
        }

        var lineas = new List<LineaCalculada>();

        foreach (var detalle in solicitud.Detalles)
        {
            var producto = await _productos.ObtenerPorIdAsync(detalle.ProductoId, ct)
                ?? throw new NoEncontradoException(
                    $"No se encontró el producto con id {detalle.ProductoId}.");

            if (producto.IdOrganizacionCreadora is not null &&
                producto.IdOrganizacionCreadora != organizacionId)
            {
                throw new AccesoDenegadoException(
                    "El producto no pertenece a la organización autenticada.");
            }

            var costo = await _productos.ObtenerPrecioCompraAsync(
                organizacionId, detalle.ProductoId, ct)
                ?? throw new AccesoDenegadoException(
                    "El producto no está disponible en la organización.");

            if (string.IsNullOrWhiteSpace(detalle.Descripcion))
            {
                throw new ReglaDeDominioException(
                    "La descripción del detalle es obligatoria.");
            }

            var (importe, utilidad) = DetalleVenta.CalcularLinea(
                detalle.Cantidad, detalle.PrecioUnitario, costo, detalle.Descuento);

            lineas.Add(new LineaCalculada(
                detalle.ProductoId,
                detalle.Descripcion.Trim(),
                detalle.Cantidad,
                detalle.PrecioUnitario,
                costo,
                detalle.Descuento,
                importe,
                utilidad));
        }

        var total = lineas.Sum(l => l.Importe);
        var fecha = DateTimeOffset.UtcNow;
        Venta? venta = null;
        var detalles = new List<DetalleVenta>();

        await _unitOfWork.EjecutarEnTransaccionAsync(async ct2 =>
        {
            var sesion = await _sesiones.ObtenerAbiertaPorTiendaAsync(
                organizacionId, tiendaId, ct2)
                ?? throw new ConflictoException(
                    "No existe una sesión de caja abierta para la tienda.");

            var correlativo = await _correlativos.ObtenerSiguienteNumeroAsync(
                tiendaId, ct2);

            venta = Venta.Crear(
                solicitud.ClienteId,
                solicitud.TrabajadorId,
                tiendaId,
                sesion.Id,
                correlativo.Serie,
                correlativo.Numero,
                total,
                solicitud.FechaEntrega,
                solicitud.Observacion,
                fecha);

            await _ventas.AgregarVentaAsync(venta, ct2);
            await _ventas.GuardarCambiosAsync(ct2);

            foreach (var linea in lineas)
            {
                var detalle = DetalleVenta.Crear(
                    venta.Id,
                    linea.ProductoId,
                    linea.Descripcion,
                    linea.Cantidad,
                    linea.PrecioUnitario,
                    linea.PrecioCostoUnitario,
                    linea.Descuento);

                detalles.Add(detalle);
                await _ventas.AgregarDetalleAsync(detalle, ct2);
            }

            await _ventas.GuardarCambiosAsync(ct2);
        }, ct);

        return AMapear(new VentaConDetalles(venta!, detalles));
    }

    public async Task<VentaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();

        var venta = await _ventas.ObtenerAsync(organizacionId, id, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la venta con id {id}.");

        await AsegurarVisibilidadAsync(
            organizacionId, usuarioId, venta.Venta.TiendaId, id, ct);

        return AMapear(venta);
    }

    public async Task<IReadOnlyList<VentaDto>> ListarAsync(
        int? tiendaId,
        int? clienteId,
        int? trabajadorId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        EstadoOrden? estadoOrden,
        bool? activo,
        CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();

        var asignaciones = await _usuarioTiendas.ListarPorUsuarioAsync(
            organizacionId, usuarioId, ct);
        var tiendasAutorizadas = asignaciones.Select(a => a.TiendaId).ToHashSet();

        if (tiendaId is not null)
        {
            if (!tiendasAutorizadas.Contains(tiendaId.Value))
            {
                throw new AccesoDenegadoException(
                    "El usuario no tiene acceso a la tienda indicada.");
            }

            tiendasAutorizadas = new HashSet<int> { tiendaId.Value };
        }

        if (tiendasAutorizadas.Count == 0)
        {
            return Array.Empty<VentaDto>();
        }

        var ventas = await _ventas.ListarAsync(
            organizacionId, tiendasAutorizadas, clienteId, trabajadorId,
            desde, hasta, estadoOrden, activo, ct);

        return ventas.Select(AMapear).ToList();
    }

    public async Task<VentaDto> CambiarEstadoAsync(
        int id, ActualizarEstadoOrdenDto solicitud, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        var venta = await ObtenerVentaEntidadAsync(
            organizacionId, usuarioId, id, ct);

        venta.CambiarEstado(solicitud.EstadoOrden);
        await _ventas.GuardarCambiosAsync(ct);

        return await ObtenerAsync(id, ct);
    }

    public async Task<VentaDto> AnularAsync(
        int id, AnularVentaDto solicitud, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        var venta = await ObtenerVentaEntidadAsync(
            organizacionId, usuarioId, id, ct);

        if (!venta.Activo)
        {
            throw new ConflictoException("La venta ya está anulada.");
        }

        var tieneMotivo = solicitud.MotivoAnulacionVentaId is not null;
        var tieneOtro = !string.IsNullOrWhiteSpace(solicitud.MotivoAnulacionOtro);

        if (tieneMotivo == tieneOtro)
        {
            throw new ReglaDeDominioException(
                "Debe indicar exactamente un motivo de anulación.");
        }

        if (tieneMotivo)
        {
            var motivo = await _motivos.ObtenerPorIdAsync(
                solicitud.MotivoAnulacionVentaId!.Value, ct);

            if (motivo is null || !motivo.Activo)
            {
                throw new ReglaDeDominioException(
                    "El motivo de anulación no es válido.");
            }
        }

        venta.Anular(
            solicitud.MotivoAnulacionVentaId,
            solicitud.MotivoAnulacionOtro);

        await _ventas.GuardarCambiosAsync(ct);

        return await ObtenerAsync(id, ct);
    }

    private async Task<Venta> ObtenerVentaEntidadAsync(
        int organizacionId, int usuarioId, int id, CancellationToken ct)
    {
        var venta = await _ventas.ObtenerEntidadAsync(organizacionId, id, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la venta con id {id}.");

        await AsegurarVisibilidadAsync(
            organizacionId, usuarioId, venta.TiendaId, id, ct);

        return venta;
    }

    private async Task AsegurarVisibilidadAsync(
        int organizacionId, int usuarioId, int tiendaId, int ventaId,
        CancellationToken ct)
    {
        if (!await _usuarioTiendas.ExisteAsync(
                organizacionId, usuarioId, tiendaId, ct))
        {
            throw new NoEncontradoException(
                $"No se encontró la venta con id {ventaId}.");
        }
    }

    private async Task AsegurarAccesoATiendaAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct)
    {
        _ = await _tiendas.ObtenerPorIdAsync(organizacionId, tiendaId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la tienda con id {tiendaId}.");

        if (!await _usuarioTiendas.ExisteAsync(
                organizacionId, usuarioId, tiendaId, ct))
        {
            throw new AccesoDenegadoException(
                "El usuario no tiene acceso a la tienda indicada.");
        }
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

    private static VentaDto AMapear(VentaConDetalles venta)
    {
        return new VentaDto(
            venta.Venta.Id,
            venta.Venta.Fecha,
            venta.Venta.FechaEntrega,
            venta.Venta.ClienteId,
            venta.Venta.TrabajadorId,
            venta.Venta.TiendaId,
            venta.Venta.SesionCajaId,
            venta.Venta.Serie,
            venta.Venta.Numero,
            venta.Venta.Total,
            venta.Venta.EstadoOrden,
            venta.Venta.Activo,
            venta.Venta.Observacion,
            venta.Venta.MotivoAnulacionVentaId,
            venta.Venta.MotivoAnulacionOtro,
            venta.Detalles.Select(d => new DetalleVentaDto(
                d.Id,
                d.ProductoId,
                d.Descripcion,
                d.Cantidad,
                d.PrecioUnitario,
                d.PrecioCostoUnitario,
                d.Descuento,
                d.Importe,
                d.Utilidad)).ToList());
    }

    private sealed record LineaCalculada(
        int ProductoId,
        string Descripcion,
        int Cantidad,
        decimal PrecioUnitario,
        decimal PrecioCostoUnitario,
        decimal Descuento,
        decimal Importe,
        decimal Utilidad);
}
