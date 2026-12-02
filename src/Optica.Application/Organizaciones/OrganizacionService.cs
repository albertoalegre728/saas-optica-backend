using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones.DTOs;
using Optica.Domain.Entities;

namespace Optica.Application.Organizaciones;

public class OrganizacionService
{
    private readonly IOrganizacionRepository _repositorio;

    public OrganizacionService(IOrganizacionRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<IReadOnlyList<OrganizacionDto>> ListarAsync(bool? activo, CancellationToken ct = default)
    {
        var organizaciones = await _repositorio.ListarAsync(activo, ct);

        return organizaciones.Select(AMapear).ToList();
    }

    public async Task<OrganizacionDto> ObtenerPorIdAsync(int id, CancellationToken ct = default)
    {
        var organizacion = await ObtenerOrganizacionAsync(id, ct);

        return AMapear(organizacion);
    }

    public async Task<OrganizacionDto> CrearAsync(CrearOrganizacionDto solicitud, CancellationToken ct = default)
    {
        var ruc = Organizacion.NormalizarRuc(solicitud.Ruc);

        if (await _repositorio.ExisteRucAsync(ruc, null, ct))
        {
            throw new ConflictoException($"Ya existe una organización con el RUC '{ruc}'.");
        }

        var organizacion = Organizacion.Crear(
            ruc,
            solicitud.RazonSocial,
            solicitud.Direccion,
            solicitud.Telefono,
            solicitud.Celular,
            DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(organizacion, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(organizacion);
    }

    public async Task<OrganizacionDto> EditarAsync(int id, EditarOrganizacionDto solicitud, CancellationToken ct = default)
    {
        var organizacion = await ObtenerOrganizacionAsync(id, ct);
        var ruc = Organizacion.NormalizarRuc(solicitud.Ruc);

        if (await _repositorio.ExisteRucAsync(ruc, id, ct))
        {
            throw new ConflictoException($"Ya existe una organización con el RUC '{ruc}'.");
        }

        organizacion.Editar(
            ruc,
            solicitud.RazonSocial,
            solicitud.Direccion,
            solicitud.Telefono,
            solicitud.Celular);

        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(organizacion);
    }

    public async Task DesactivarAsync(int id, CancellationToken ct = default)
    {
        var organizacion = await ObtenerOrganizacionAsync(id, ct);
        organizacion.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int id, CancellationToken ct = default)
    {
        var organizacion = await ObtenerOrganizacionAsync(id, ct);
        organizacion.Activar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    private async Task<Organizacion> ObtenerOrganizacionAsync(int id, CancellationToken ct)
    {
        var organizacion = await _repositorio.ObtenerPorIdAsync(id, ct);

        if (organizacion is null)
        {
            throw new NoEncontradoException($"No se encontró la organización con id {id}.");
        }

        return organizacion;
    }

    private static OrganizacionDto AMapear(Organizacion organizacion)
    {
        return new OrganizacionDto(
            organizacion.Id,
            organizacion.Ruc,
            organizacion.RazonSocial,
            organizacion.Direccion,
            organizacion.Telefono,
            organizacion.Celular,
            organizacion.Activo,
            organizacion.FechaCreacion);
    }
}
