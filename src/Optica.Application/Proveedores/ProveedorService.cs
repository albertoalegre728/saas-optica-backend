using Optica.Application.Common.Exceptions;
using Optica.Application.Organizaciones;
using Optica.Application.Proveedores.DTOs;
using Optica.Domain.Entities;
using Optica.Domain.Exceptions;

namespace Optica.Application.Proveedores;

public class ProveedorService
{
    private readonly IProveedorRepository _proveedores;
    private readonly IOrganizacionProveedorRepository _asociaciones;
    private readonly IOrganizacionRepository _organizaciones;

    public ProveedorService(
        IProveedorRepository proveedores,
        IOrganizacionProveedorRepository asociaciones,
        IOrganizacionRepository organizaciones)
    {
        _proveedores = proveedores;
        _asociaciones = asociaciones;
        _organizaciones = organizaciones;
    }

    public async Task<ProveedorDto> CrearOAsociarAsync(
        int organizacionId, CrearProveedorDto solicitud, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var ruc = Proveedor.NormalizarRuc(solicitud.Ruc);
        var proveedor = await _proveedores.ObtenerPorRucAsync(ruc, ct);

        if (proveedor is null)
        {
            proveedor = Proveedor.Crear(
                ruc,
                solicitud.RazonSocial,
                solicitud.NombreComercial,
                solicitud.Direccion,
                solicitud.Telefono,
                solicitud.Celular,
                solicitud.Email,
                DateTimeOffset.UtcNow);

            await _proveedores.AgregarAsync(proveedor, ct);
            await _proveedores.GuardarCambiosAsync(ct);
        }

        var asociacion = await _asociaciones.ObtenerAsync(organizacionId, proveedor.Id, ct);

        if (asociacion is null)
        {
            if (!proveedor.Activo)
            {
                throw new ReglaDeDominioException(
                    "No se puede asociar un proveedor inactivo globalmente.");
            }

            asociacion = OrganizacionProveedor.Crear(organizacionId, proveedor.Id, DateTimeOffset.UtcNow);
            await _asociaciones.AgregarAsync(asociacion, ct);
            await _asociaciones.GuardarCambiosAsync(ct);
        }

        return AMapear(proveedor, asociacion.Activo);
    }

    public async Task<IReadOnlyList<ProveedorDto>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var asociaciones = await _asociaciones.ListarAsync(organizacionId, activo, ct);

        if (asociaciones.Count == 0)
        {
            return Array.Empty<ProveedorDto>();
        }

        var ids = asociaciones.Select(a => a.ProveedorId).ToArray();
        var proveedores = (await _proveedores.ObtenerPorIdsAsync(ids, ct)).ToDictionary(p => p.Id);

        return asociaciones
            .Where(a => proveedores.ContainsKey(a.ProveedorId))
            .Select(a => AMapear(proveedores[a.ProveedorId], a.Activo))
            .ToList();
    }

    public async Task<ProveedorDto> ObtenerAsync(
        int organizacionId, int proveedorId, CancellationToken ct = default)
    {
        var asociacion = await _asociaciones.ObtenerAsync(organizacionId, proveedorId, ct);

        if (asociacion is null)
        {
            throw new NoEncontradoException(
                $"El proveedor {proveedorId} no está asociado a la organización.");
        }

        var proveedor = await _proveedores.ObtenerPorIdAsync(proveedorId, ct)
            ?? throw new NoEncontradoException($"No se encontró el proveedor con id {proveedorId}.");

        return AMapear(proveedor, asociacion.Activo);
    }

    public async Task DesactivarAsociacionAsync(
        int organizacionId, int proveedorId, CancellationToken ct = default)
    {
        var asociacion = await ObtenerAsociacionAsync(organizacionId, proveedorId, ct);
        asociacion.Desactivar();
        await _asociaciones.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsociacionAsync(
        int organizacionId, int proveedorId, CancellationToken ct = default)
    {
        var asociacion = await ObtenerAsociacionAsync(organizacionId, proveedorId, ct);

        var proveedor = await _proveedores.ObtenerPorIdAsync(proveedorId, ct)
            ?? throw new NoEncontradoException($"No se encontró el proveedor con id {proveedorId}.");

        if (!proveedor.Activo)
        {
            throw new ReglaDeDominioException(
                "No se puede reactivar la asociación: el proveedor está inactivo globalmente.");
        }

        asociacion.Activar();
        await _asociaciones.GuardarCambiosAsync(ct);
    }

    public async Task<ProveedorDto> ActualizarMaestroAsync(
        int proveedorId, ActualizarProveedorDto solicitud, CancellationToken ct = default)
    {
        var proveedor = await _proveedores.ObtenerPorIdAsync(proveedorId, ct)
            ?? throw new NoEncontradoException($"No se encontró el proveedor con id {proveedorId}.");

        var ruc = Proveedor.NormalizarRuc(solicitud.Ruc);

        if (await _proveedores.ExisteRucAsync(ruc, proveedorId, ct))
        {
            throw new ConflictoException($"Ya existe un proveedor con el RUC '{ruc}'.");
        }

        proveedor.Editar(
            ruc,
            solicitud.RazonSocial,
            solicitud.NombreComercial,
            solicitud.Direccion,
            solicitud.Telefono,
            solicitud.Celular,
            solicitud.Email);

        await _proveedores.GuardarCambiosAsync(ct);

        return AMapear(proveedor, null);
    }

    public async Task DesactivarGlobalAsync(int proveedorId, CancellationToken ct = default)
    {
        var proveedor = await _proveedores.ObtenerPorIdAsync(proveedorId, ct)
            ?? throw new NoEncontradoException($"No se encontró el proveedor con id {proveedorId}.");

        proveedor.Desactivar();
        await _proveedores.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarGlobalAsync(int proveedorId, CancellationToken ct = default)
    {
        var proveedor = await _proveedores.ObtenerPorIdAsync(proveedorId, ct)
            ?? throw new NoEncontradoException($"No se encontró el proveedor con id {proveedorId}.");

        proveedor.Activar();
        await _proveedores.GuardarCambiosAsync(ct);
    }

    private async Task AsegurarOrganizacionAsync(int organizacionId, CancellationToken ct)
    {
        var organizacion = await _organizaciones.ObtenerPorIdAsync(organizacionId, ct);

        if (organizacion is null)
        {
            throw new NoEncontradoException($"No se encontró la organización con id {organizacionId}.");
        }
    }

    private async Task<OrganizacionProveedor> ObtenerAsociacionAsync(
        int organizacionId, int proveedorId, CancellationToken ct)
    {
        var asociacion = await _asociaciones.ObtenerAsync(organizacionId, proveedorId, ct);

        if (asociacion is null)
        {
            throw new NoEncontradoException(
                $"El proveedor {proveedorId} no está asociado a la organización.");
        }

        return asociacion;
    }

    private static ProveedorDto AMapear(Proveedor proveedor, bool? asociacionActiva)
    {
        return new ProveedorDto(
            proveedor.Id,
            proveedor.Ruc,
            proveedor.RazonSocial,
            proveedor.NombreComercial,
            proveedor.Direccion,
            proveedor.Telefono,
            proveedor.Celular,
            proveedor.Email,
            proveedor.Activo,
            proveedor.FechaCreacion,
            asociacionActiva);
    }
}
