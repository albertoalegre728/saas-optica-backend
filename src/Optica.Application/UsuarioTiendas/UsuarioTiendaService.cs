using Optica.Application.Common.Exceptions;
using Optica.Application.Tiendas;
using Optica.Application.UsuarioTiendas.DTOs;
using Optica.Application.Usuarios;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.UsuarioTiendas;

public class UsuarioTiendaService
{
    private readonly IUsuarioTiendaRepository _asignaciones;
    private readonly IUsuarioRepository _usuarios;
    private readonly ITiendaRepository _tiendas;

    public UsuarioTiendaService(
        IUsuarioTiendaRepository asignaciones,
        IUsuarioRepository usuarios,
        ITiendaRepository tiendas)
    {
        _asignaciones = asignaciones;
        _usuarios = usuarios;
        _tiendas = tiendas;
    }

    public async Task<UsuarioTiendaDto> AsignarAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct = default)
    {
        var usuario = await _usuarios.ObtenerPorIdAsync(organizacionId, usuarioId, ct);

        if (usuario is null)
        {
            throw new NoEncontradoException($"No se encontró el usuario con id {usuarioId}.");
        }

        var tienda = await _tiendas.ObtenerPorIdAsync(organizacionId, tiendaId, ct);

        if (tienda is null)
        {
            throw new NoEncontradoException($"No se encontró la tienda con id {tiendaId}.");
        }

        if (!usuario.Activo)
        {
            throw new ReglaDeDominioException("No se puede asignar una tienda a un usuario inactivo.");
        }

        if (!tienda.Activo)
        {
            throw new ReglaDeDominioException("No se puede asignar una tienda inactiva.");
        }

        if (await _asignaciones.ExisteAsync(organizacionId, usuarioId, tiendaId, ct))
        {
            throw new ConflictoException("El usuario ya tiene asignada esa tienda.");
        }

        var asignacion = UsuarioTienda.Crear(organizacionId, usuarioId, tiendaId, DateTimeOffset.UtcNow);

        await _asignaciones.AgregarAsync(asignacion, ct);
        await _asignaciones.GuardarCambiosAsync(ct);

        return AMapear(asignacion);
    }

    public async Task<IReadOnlyList<UsuarioTiendaDto>> ListarAsync(
        int organizacionId, int usuarioId, CancellationToken ct = default)
    {
        var usuario = await _usuarios.ObtenerPorIdAsync(organizacionId, usuarioId, ct);

        if (usuario is null)
        {
            throw new NoEncontradoException($"No se encontró el usuario con id {usuarioId}.");
        }

        var asignaciones = await _asignaciones.ListarPorUsuarioAsync(organizacionId, usuarioId, ct);

        return asignaciones.Select(AMapear).ToList();
    }

    public async Task RetirarAsync(
        int organizacionId, int usuarioId, int tiendaId, CancellationToken ct = default)
    {
        var asignacion = await _asignaciones.ObtenerAsync(organizacionId, usuarioId, tiendaId, ct);

        if (asignacion is null)
        {
            throw new NoEncontradoException(
                $"No existe una asignación de la tienda {tiendaId} para el usuario {usuarioId}.");
        }

        await _asignaciones.EliminarAsync(asignacion, ct);
        await _asignaciones.GuardarCambiosAsync(ct);
    }

    private static UsuarioTiendaDto AMapear(UsuarioTienda asignacion)
    {
        return new UsuarioTiendaDto(
            asignacion.Id,
            asignacion.UsuarioId,
            asignacion.TiendaId,
            asignacion.FechaCreacion);
    }
}
