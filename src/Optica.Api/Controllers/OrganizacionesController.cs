using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Organizaciones;
using Optica.Application.Organizaciones.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Platform")]
[Route("api/platform/organizaciones")]
public class OrganizacionesController : ControllerBase
{
    private readonly OrganizacionService _servicio;

    public OrganizacionesController(OrganizacionService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OrganizacionDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var organizaciones = await _servicio.ListarAsync(activo, ct);

        return Ok(organizaciones);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<OrganizacionDto>> Obtener(int id, CancellationToken ct)
    {
        var organizacion = await _servicio.ObtenerPorIdAsync(id, ct);

        return Ok(organizacion);
    }

    [HttpPost]
    public async Task<ActionResult<OrganizacionDto>> Crear(
        [FromBody] CrearOrganizacionDto solicitud,
        CancellationToken ct)
    {
        var organizacion = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/platform/organizaciones/{organizacion.Id}", organizacion);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<OrganizacionDto>> Editar(
        int id,
        [FromBody] EditarOrganizacionDto solicitud,
        CancellationToken ct)
    {
        var organizacion = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(organizacion);
    }

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        await _servicio.DesactivarAsync(id, ct);

        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int id, CancellationToken ct)
    {
        await _servicio.ReactivarAsync(id, ct);

        return NoContent();
    }
}
