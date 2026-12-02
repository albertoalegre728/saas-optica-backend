using Optica.Application.Authentication;
using Optica.Application.Common.Exceptions;
using Optica.Application.CorrelativosVenta.DTOs;
using Optica.Application.Tiendas;
using Optica.Application.UsuarioTiendas;
using Optica.Domain.Entities;

namespace Optica.Application.CorrelativosVenta;

public class CorrelativoVentaService
{
    private readonly ICorrelativoVentaRepository _repositorio;
    private readonly ITiendaRepository _tiendas;
    private readonly IUsuarioTiendaRepository _usuarioTiendas;
    private readonly IUsuarioContext _contexto;

    public CorrelativoVentaService(
        ICorrelativoVentaRepository repositorio,
        ITiendaRepository tiendas,
        IUsuarioTiendaRepository usuarioTiendas,
        IUsuarioContext contexto)
    {
        _repositorio = repositorio;
        _tiendas = tiendas;
        _usuarioTiendas = usuarioTiendas;
        _contexto = contexto;
    }

    public async Task<CorrelativoVentaDto> CrearAsync(
        CrearCorrelativoVentaDto solicitud, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        await AsegurarTiendaAutorizadaAsync(organizacionId, usuarioId, solicitud.TiendaId, ct);

        if (await _repositorio.ExistePorTiendaAsync(solicitud.TiendaId, ct))
        {
            throw new ConflictoException(
                "La tienda ya tiene una configuración de correlativo de venta.");
        }

        var correlativo = CorrelativoVenta.Crear(
            solicitud.TiendaId,
            solicitud.Serie,
            solicitud.NumeroInicial,
            DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(correlativo, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(correlativo);
    }

    public async Task<CorrelativoVentaDto> ObtenerPorTiendaAsync(
        int tiendaId, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        await AsegurarTiendaAutorizadaAsync(organizacionId, usuarioId, tiendaId, ct);

        var correlativo = await _repositorio.ObtenerPorTiendaAsync(
            organizacionId, tiendaId, ct)
            ?? throw new NoEncontradoException(
                "La tienda no tiene una configuración de correlativo de venta.");

        return AMapear(correlativo);
    }

    public async Task<CorrelativoVentaDto> EditarSerieAsync(
        int id, EditarCorrelativoVentaDto solicitud, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        var correlativo = await ObtenerCorrelativoAutorizadoAsync(
            organizacionId, usuarioId, id, ct);

        correlativo.EditarSerie(solicitud.Serie);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(correlativo);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        var correlativo = await ObtenerCorrelativoAutorizadoAsync(
            organizacionId, usuarioId, id, ct);

        correlativo.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var (organizacionId, usuarioId) = ObtenerContexto();
        var correlativo = await ObtenerCorrelativoAutorizadoAsync(
            organizacionId, usuarioId, id, ct);

        correlativo.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<CorrelativoVenta> ObtenerCorrelativoAutorizadoAsync(
        int organizacionId, int usuarioId, int id, CancellationToken ct)
    {
        var correlativo = await _repositorio.ObtenerPorIdAsync(organizacionId, id, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró el correlativo de venta con id {id}.");

        await AsegurarAccesoATiendaAsync(
            organizacionId, usuarioId, correlativo.TiendaId, ct);

        return correlativo;
    }

    private async Task AsegurarTiendaAutorizadaAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct)
    {
        _ = await _tiendas.ObtenerPorIdAsync(organizacionId, tiendaId, ct)
            ?? throw new NoEncontradoException(
                $"No se encontró la tienda con id {tiendaId}.");

        await AsegurarAccesoATiendaAsync(organizacionId, usuarioId, tiendaId, ct);
    }

    private async Task AsegurarAccesoATiendaAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct)
    {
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

    private static CorrelativoVentaDto AMapear(CorrelativoVenta correlativo)
    {
        return new CorrelativoVentaDto(
            correlativo.Id,
            correlativo.TiendaId,
            correlativo.Serie,
            correlativo.UltimoNumero,
            correlativo.Activo,
            correlativo.FechaCreacion);
    }
}
