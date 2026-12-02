using Optica.Application.Authentication;
using Optica.Application.Common.Exceptions;
using Optica.Application.SesionesCaja.DTOs;
using Optica.Application.Tiendas;
using Optica.Application.Trabajadores;
using Optica.Application.UsuarioTiendas;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.SesionesCaja;

public class SesionCajaService
{
    private readonly ISesionCajaRepository _repositorio;
    private readonly ITiendaRepository _tiendas;
    private readonly ITrabajadorRepository _trabajadores;
    private readonly IUsuarioTiendaRepository _usuarioTiendas;
    private readonly IUsuarioContext _contexto;

    public SesionCajaService(
        ISesionCajaRepository repositorio,
        ITiendaRepository tiendas,
        ITrabajadorRepository trabajadores,
        IUsuarioTiendaRepository usuarioTiendas,
        IUsuarioContext contexto)
    {
        _repositorio = repositorio;
        _tiendas = tiendas;
        _trabajadores = trabajadores;
        _usuarioTiendas = usuarioTiendas;
        _contexto = contexto;
    }

    public async Task<SesionCajaDto> AbrirAsync(
        AbrirSesionCajaDto solicitud, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();

        _ = await _tiendas.ObtenerPorIdAsync(organizacionId, solicitud.TiendaId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la tienda con id {solicitud.TiendaId}.");

        if (!await _usuarioTiendas.ExisteAsync(
                organizacionId, usuarioId, solicitud.TiendaId, ct))
        {
            throw new AccesoDenegadoException(
                "El usuario no tiene acceso a la tienda indicada.");
        }

        var trabajador = await _trabajadores.ObtenerPorIdAsync(
            organizacionId, solicitud.TrabajadorId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el trabajador con id {solicitud.TrabajadorId}.");

        if (!trabajador.Activo)
        {
            throw new ReglaDeDominioException("El trabajador responsable está inactivo.");
        }

        if (await _repositorio.ExisteAbiertaAsync(solicitud.TiendaId, ct))
        {
            throw new ConflictoException(
                "Ya existe una sesión de caja abierta para la tienda.");
        }

        var sesion = SesionCaja.Abrir(
            solicitud.TiendaId,
            solicitud.TrabajadorId,
            usuarioId,
            solicitud.EfectivoApertura,
            solicitud.Observacion,
            DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(sesion, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(new SesionCajaConDetalles(
            sesion, Array.Empty<CierreCajaDetalle>()));
    }

    public async Task<SesionCajaDto> ObtenerAsync(int id, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();

        var sesion = await _repositorio.ObtenerAsync(organizacionId, id, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la sesión de caja con id {id}.");

        if (!await _usuarioTiendas.ExisteAsync(
                organizacionId, usuarioId, sesion.Sesion.TiendaId, ct))
        {
            throw new NoEncontradoException(
                $"No se encontró la sesión de caja con id {id}.");
        }

        return AMapear(sesion);
    }

    public async Task<IReadOnlyList<SesionCajaDto>> ListarAsync(
        int? tiendaId,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        bool? abierta,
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
            return Array.Empty<SesionCajaDto>();
        }

        var sesiones = await _repositorio.ListarAsync(
            organizacionId, tiendasAutorizadas, desde, hasta, abierta, ct);

        return sesiones.Select(AMapear).ToList();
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

    private static SesionCajaDto AMapear(SesionCajaConDetalles sesion)
    {
        return new SesionCajaDto(
            sesion.Sesion.Id,
            sesion.Sesion.TiendaId,
            sesion.Sesion.FechaApertura,
            sesion.Sesion.FechaCierre,
            sesion.Sesion.EfectivoApertura,
            sesion.Sesion.EfectivoContado,
            sesion.Sesion.TrabajadorId,
            sesion.Sesion.UsuarioAperturaId,
            sesion.Sesion.UsuarioCierreId,
            sesion.Sesion.Observacion,
            sesion.Detalles.Select(d => new CierreCajaDetalleDto(
                d.Id, d.SesionCajaId, d.MedioPagoId, d.Monto)).ToList());
    }
}
