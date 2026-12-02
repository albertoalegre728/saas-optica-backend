using Optica.Application.Authentication;
using Optica.Application.Common.Exceptions;
using Optica.Application.Tiendas;
using Optica.Application.UbicacionesInventario.DTOs;
using Optica.Application.UsuarioTiendas;
using Optica.Domain.Entities;

namespace Optica.Application.UbicacionesInventario;

public class UbicacionInventarioService
{
    private readonly IUbicacionInventarioRepository _repositorio;
    private readonly ITiendaRepository _tiendas;
    private readonly IUsuarioTiendaRepository _usuarioTiendas;
    private readonly IUsuarioContext _contexto;

    public UbicacionInventarioService(
        IUbicacionInventarioRepository repositorio,
        ITiendaRepository tiendas,
        IUsuarioTiendaRepository usuarioTiendas,
        IUsuarioContext contexto)
    {
        _repositorio = repositorio;
        _tiendas = tiendas;
        _usuarioTiendas = usuarioTiendas;
        _contexto = contexto;
    }

    public async Task<IReadOnlyList<UbicacionInventarioDto>> ListarAsync(
        int tiendaId, bool? activo, CancellationToken ct = default)
    {
        await AsegurarAccesoAsync(tiendaId, ct);

        var ubicaciones = await _repositorio.ListarAsync(tiendaId, activo, ct);

        return ubicaciones.Select(AMapear).ToList();
    }

    public async Task<UbicacionInventarioDto> ObtenerAsync(
        int tiendaId, int id, CancellationToken ct = default)
    {
        await AsegurarAccesoAsync(tiendaId, ct);
        var ubicacion = await ObtenerUbicacionAsync(tiendaId, id, ct);

        return AMapear(ubicacion);
    }

    public async Task<UbicacionInventarioDto> CrearAsync(
        int tiendaId, CrearUbicacionInventarioDto solicitud, CancellationToken ct = default)
    {
        await AsegurarAccesoAsync(tiendaId, ct);

        var nombre = UbicacionInventario.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(tiendaId, nombre, null, ct))
        {
            throw new ConflictoException(
                $"Ya existe una ubicación con el nombre '{nombre}' en la tienda.");
        }

        var ubicacion = UbicacionInventario.Crear(tiendaId, nombre, DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(ubicacion, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(ubicacion);
    }

    public async Task<UbicacionInventarioDto> EditarAsync(
        int tiendaId, int id, EditarUbicacionInventarioDto solicitud, CancellationToken ct = default)
    {
        await AsegurarAccesoAsync(tiendaId, ct);
        var ubicacion = await ObtenerUbicacionAsync(tiendaId, id, ct);

        var nombre = UbicacionInventario.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(tiendaId, nombre, id, ct))
        {
            throw new ConflictoException(
                $"Ya existe una ubicación con el nombre '{nombre}' en la tienda.");
        }

        ubicacion.Editar(nombre);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(ubicacion);
    }

    public async Task DesactivarAsync(int tiendaId, int id, CancellationToken ct = default)
    {
        await AsegurarAccesoAsync(tiendaId, ct);
        var ubicacion = await ObtenerUbicacionAsync(tiendaId, id, ct);
        ubicacion.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int tiendaId, int id, CancellationToken ct = default)
    {
        await AsegurarAccesoAsync(tiendaId, ct);
        var ubicacion = await ObtenerUbicacionAsync(tiendaId, id, ct);
        ubicacion.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task AsegurarAccesoAsync(int tiendaId, CancellationToken ct)
    {
        var organizacionId = _contexto.OrganizacionId
            ?? throw new AccesoDenegadoException(
                "No se pudo determinar la organización autenticada.");

        var usuarioId = _contexto.UsuarioId
            ?? throw new AccesoDenegadoException(
                "No se pudo determinar el usuario autenticado.");

        var tienda = await _tiendas.ObtenerPorIdAsync(organizacionId, tiendaId, ct);

        if (tienda is null)
        {
            throw new NoEncontradoException($"No se encontró la tienda con id {tiendaId}.");
        }

        if (!await _usuarioTiendas.ExisteAsync(organizacionId, usuarioId, tiendaId, ct))
        {
            throw new AccesoDenegadoException(
                "El usuario no tiene acceso a la tienda indicada.");
        }
    }

    private async Task<UbicacionInventario> ObtenerUbicacionAsync(
        int tiendaId, int id, CancellationToken ct)
    {
        var ubicacion = await _repositorio.ObtenerAsync(tiendaId, id, ct);

        if (ubicacion is null)
        {
            throw new NoEncontradoException(
                $"No se encontró la ubicación de inventario con id {id}.");
        }

        return ubicacion;
    }

    private static UbicacionInventarioDto AMapear(UbicacionInventario ubicacion)
    {
        return new UbicacionInventarioDto(
            ubicacion.Id,
            ubicacion.Nombre,
            ubicacion.TiendaId,
            ubicacion.Activo,
            ubicacion.FechaCreacion);
    }
}
