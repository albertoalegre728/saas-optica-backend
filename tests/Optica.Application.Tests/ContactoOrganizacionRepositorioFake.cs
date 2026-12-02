using Optica.Application.ContactosOrganizacion;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class ContactoOrganizacionRepositorioFake : IContactoOrganizacionRepository
{
    private readonly List<ContactoOrganizacion> _contactos = new();
    private int _siguienteId = 1;

    public IReadOnlyList<ContactoOrganizacion> Todos => _contactos;

    public void Sembrar(ContactoOrganizacion contacto)
    {
        if (contacto.Id == 0)
        {
            contacto.AsignarId(_siguienteId++);
        }

        _contactos.Add(contacto);
    }

    public Task<IReadOnlyList<ContactoOrganizacion>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<ContactoOrganizacion> resultado = _contactos
            .Where(c => c.OrganizacionId == organizacionId)
            .Where(c => activo is null || c.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<ContactoOrganizacion?> ObtenerPorIdAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(
            _contactos.FirstOrDefault(c => c.Id == id && c.OrganizacionId == organizacionId));
    }

    public Task<ContactoOrganizacion?> ObtenerPrincipalActivoAsync(
        int organizacionId, int? excluirId = null, CancellationToken ct = default)
    {
        return Task.FromResult(_contactos.FirstOrDefault(c =>
            c.OrganizacionId == organizacionId &&
            c.EsPrincipal &&
            c.Activo &&
            (excluirId is null || c.Id != excluirId)));
    }

    public Task AgregarAsync(ContactoOrganizacion contacto, CancellationToken ct = default)
    {
        contacto.AsignarId(_siguienteId++);
        _contactos.Add(contacto);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
