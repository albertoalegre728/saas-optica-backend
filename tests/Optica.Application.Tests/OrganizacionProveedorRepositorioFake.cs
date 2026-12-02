using Optica.Application.Proveedores;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class OrganizacionProveedorRepositorioFake : IOrganizacionProveedorRepository
{
    private readonly List<OrganizacionProveedor> _asociaciones = new();

    public IReadOnlyList<OrganizacionProveedor> Todas => _asociaciones;

    public void Sembrar(OrganizacionProveedor asociacion)
    {
        _asociaciones.Add(asociacion);
    }

    public Task<OrganizacionProveedor?> ObtenerAsync(int organizacionId, int proveedorId, CancellationToken ct = default)
    {
        return Task.FromResult(_asociaciones.FirstOrDefault(a =>
            a.OrganizacionId == organizacionId && a.ProveedorId == proveedorId));
    }

    public Task<IReadOnlyList<OrganizacionProveedor>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<OrganizacionProveedor> resultado = _asociaciones
            .Where(a => a.OrganizacionId == organizacionId)
            .Where(a => activo is null || a.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task AgregarAsync(OrganizacionProveedor asociacion, CancellationToken ct = default)
    {
        _asociaciones.Add(asociacion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
