using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.ContactosOrganizacion;
using Optica.Application.ContactosOrganizacion.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Platform")]
[Route("api/platform/organizaciones/{organizacionId:int}/contactos")]
public class ContactosOrganizacionController : ControllerBase
{
    private readonly ContactoOrganizacionService _servicio;

    public ContactosOrganizacionController(ContactoOrganizacionService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ContactoOrganizacionDto>>> Listar(
        int organizacionId,
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var contactos = await _servicio.ListarAsync(organizacionId, activo, ct);

        return Ok(contactos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ContactoOrganizacionDto>> Obtener(
        int organizacionId,
        int id,
        CancellationToken ct)
    {
        var contacto = await _servicio.ObtenerAsync(organizacionId, id, ct);

        return Ok(contacto);
    }

    [HttpPost]
    public async Task<ActionResult<ContactoOrganizacionDto>> Crear(
        int organizacionId,
        [FromBody] CrearContactoOrganizacionDto solicitud,
        CancellationToken ct)
    {
        var contacto = await _servicio.CrearAsync(organizacionId, solicitud, ct);

        return Created($"/api/platform/organizaciones/{organizacionId}/contactos/{contacto.Id}", contacto);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ContactoOrganizacionDto>> Editar(
        int organizacionId,
        int id,
        [FromBody] EditarContactoOrganizacionDto solicitud,
        CancellationToken ct)
    {
        var contacto = await _servicio.EditarAsync(organizacionId, id, solicitud, ct);

        return Ok(contacto);
    }

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Desactivar(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.DesactivarAsync(organizacionId, id, ct);

        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.ReactivarAsync(organizacionId, id, ct);

        return NoContent();
    }
}
