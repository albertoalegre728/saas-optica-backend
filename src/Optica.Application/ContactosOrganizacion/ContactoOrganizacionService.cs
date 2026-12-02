using Optica.Application.Common.Exceptions;
using Optica.Application.ContactosOrganizacion.DTOs;
using Optica.Application.Organizaciones;
using Optica.Domain.Entities;

namespace Optica.Application.ContactosOrganizacion;

public class ContactoOrganizacionService
{
    private readonly IContactoOrganizacionRepository _repositorio;
    private readonly IOrganizacionRepository _organizaciones;

    public ContactoOrganizacionService(
        IContactoOrganizacionRepository repositorio,
        IOrganizacionRepository organizaciones)
    {
        _repositorio = repositorio;
        _organizaciones = organizaciones;
    }

    public async Task<IReadOnlyList<ContactoOrganizacionDto>> ListarAsync(
        int organizacionId, bool? activo, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        var contactos = await _repositorio.ListarAsync(organizacionId, activo, ct);

        return contactos.Select(AMapear).ToList();
    }

    public async Task<ContactoOrganizacionDto> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        var contacto = await ObtenerContactoAsync(organizacionId, id, ct);

        return AMapear(contacto);
    }

    public async Task<ContactoOrganizacionDto> CrearAsync(
        int organizacionId, CrearContactoOrganizacionDto solicitud, CancellationToken ct = default)
    {
        await AsegurarOrganizacionAsync(organizacionId, ct);

        if (solicitud.EsPrincipal)
        {
            await QuitarPrincipalActualAsync(organizacionId, null, ct);
        }

        var contacto = ContactoOrganizacion.Crear(
            organizacionId,
            solicitud.Nombres,
            solicitud.ApellidoPaterno,
            solicitud.ApellidoMaterno,
            solicitud.Dni,
            solicitud.Email,
            solicitud.Telefono,
            solicitud.Celular,
            solicitud.Cargo,
            solicitud.EsPrincipal,
            DateTimeOffset.UtcNow);

        await _repositorio.AgregarAsync(contacto, ct);
        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(contacto);
    }

    public async Task<ContactoOrganizacionDto> EditarAsync(
        int organizacionId, int id, EditarContactoOrganizacionDto solicitud, CancellationToken ct = default)
    {
        var contacto = await ObtenerContactoAsync(organizacionId, id, ct);

        if (solicitud.EsPrincipal && !contacto.EsPrincipal)
        {
            await QuitarPrincipalActualAsync(organizacionId, id, ct);
        }

        contacto.Editar(
            solicitud.Nombres,
            solicitud.ApellidoPaterno,
            solicitud.ApellidoMaterno,
            solicitud.Dni,
            solicitud.Email,
            solicitud.Telefono,
            solicitud.Celular,
            solicitud.Cargo,
            solicitud.EsPrincipal);

        await _repositorio.GuardarCambiosAsync(ct);

        return AMapear(contacto);
    }

    public async Task DesactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var contacto = await ObtenerContactoAsync(organizacionId, id, ct);
        contacto.Desactivar();
        await _repositorio.GuardarCambiosAsync(ct);
    }

    public async Task ReactivarAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        var contacto = await ObtenerContactoAsync(organizacionId, id, ct);
        contacto.Activar();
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

    private async Task<ContactoOrganizacion> ObtenerContactoAsync(
        int organizacionId, int id, CancellationToken ct)
    {
        var contacto = await _repositorio.ObtenerPorIdAsync(organizacionId, id, ct);

        if (contacto is null)
        {
            throw new NoEncontradoException($"No se encontró el contacto con id {id}.");
        }

        return contacto;
    }

    private async Task QuitarPrincipalActualAsync(int organizacionId, int? excluirId, CancellationToken ct)
    {
        var principal = await _repositorio.ObtenerPrincipalActivoAsync(organizacionId, excluirId, ct);

        if (principal is not null)
        {
            principal.QuitarPrincipal();
            await _repositorio.GuardarCambiosAsync(ct);
        }
    }

    private static ContactoOrganizacionDto AMapear(ContactoOrganizacion contacto)
    {
        return new ContactoOrganizacionDto(
            contacto.Id,
            contacto.OrganizacionId,
            contacto.Nombres,
            contacto.ApellidoPaterno,
            contacto.ApellidoMaterno,
            contacto.Dni,
            contacto.Email,
            contacto.Telefono,
            contacto.Celular,
            contacto.Cargo,
            contacto.EsPrincipal,
            contacto.Activo,
            contacto.FechaCreacion);
    }
}
