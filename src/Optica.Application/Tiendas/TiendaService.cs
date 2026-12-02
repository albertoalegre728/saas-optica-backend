using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones;
using Optica.Application.Tiendas.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.Tiendas;

public class TiendaService
{
    private readonly ITiendaRepository _repositorio;
    private readonly IOrganizacionRepository _organizaciones;

    public TiendaService(ITiendaRepository repositorio, IOrganizacionRepository organizaciones)
    {
        _repositorio = repositorio;
        _organizaciones = organizaciones;
    }

    public async Task<IReadOnlyList<TiendaDto>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var tiendas = await _repositorio.ListarAsync(organizacionId, activo, ct);

        return tiendas.Select(AMapear).ToList();
    }

    public async Task<TiendaDto> ObtenerAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var tienda = await ObtenerTiendaAsync(organizacionId, id, ct);

        return AMapear(tienda);
    }

    public async Task<TiendaDto> CrearAsync(
        int organizacionId, CrearTiendaDto solicitud, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var nombre = Tienda.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(organizacionId, nombre, null, ct))
        {
            throw new ConflictoException(
                $"Ya existe una tienda con el nombre '{nombre}' en la organización.");
        }

        var tienda = Tienda.Crear(
            organizacionId,
            nombre,
            solicitud.Direccion,
            solicitud.Telefono,
            solicitud.Celular,
            DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(tienda, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(tienda);
    }

    public async Task<TiendaDto> EditarAsync(
        int organizacionId, int id, EditarTiendaDto solicitud, CancellationToken ct = default)
    {
        var tienda = await ObtenerTiendaAsync(organizacionId, id, ct);
        var nombre = Tienda.NormalizarNombre(solicitud.Nombre);

        if (await _repositorio.ExisteNombreAsync(organizacionId, nombre, id, ct))
        {
            throw new ConflictoException(
                $"Ya existe una tienda con el nombre '{nombre}' en la organización.");
        }

        tienda.Editar(nombre, solicitud.Direccion, solicitud.Telefono, solicitud.Celular);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(tienda);
    }

    public async Task DesactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var tienda = await ObtenerTiendaAsync(organizacionId, id, ct);
        tienda.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var tienda = await ObtenerTiendaAsync(organizacionId, id, ct);
        tienda.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task AsegurarOrganizacionAsync(int organizacionId, CancellationToken ct)
    {
        var organizacion = await _organizaciones.ObtenerPorIdAsync(organizacionId, ct);

        if (organizacion is null)
        {
            throw new NoEncontradoException($"No se encontró la organización con id {organizacionId}.");
        }
    }

    private async Task<Tienda> ObtenerTiendaAsync(int organizacionId, int id, CancellationToken ct)
    {
        var tienda = await _repositorio.ObtenerPorIdAsync(organizacionId, id, ct);

        if (tienda is null)
        {
            throw new NoEncontradoException($"No se encontró la tienda con id {id}.");
        }

        return tienda;
    }

    private static TiendaDto AMapear(Tienda tienda)
    {
        return new TiendaDto(
            tienda.Id,
            tienda.OrganizacionId,
            tienda.Nombre,
            tienda.Direccion,
            tienda.Telefono,
            tienda.Celular,
            tienda.Activo,
            tienda.FechaCreacion);
    }
}
