using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Roles;
using Optica.Application.Roles.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Platform")]
[Route("api/organizaciones/{organizacionId:int}/roles")]
public class RolesController : ControllerBase
{
    private readonly RolService _servicio;

    public RolesController(RolService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RolDto>>> Listar(int organizacionId, CancellationToken ct)
    {
        var roles = await _servicio.ListarAsync(organizacionId, ct);

        return Ok(roles);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<RolDto>> Obtener(int organizacionId, int id, CancellationToken ct)
    {
        var rol = await _servicio.ObtenerAsync(organizacionId, id, ct);

        return Ok(rol);
    }

    [HttpPost]
    public async Task<ActionResult<RolDto>> Crear(
        int organizacionId,
        [FromBody] CrearRolDto solicitud,
        CancellationToken ct)
    {
        var rol = await _servicio.CrearAsync(organizacionId, solicitud, ct);

        return Created($"/api/organizaciones/{organizacionId}/roles/{rol.Id}", rol);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<RolDto>> Editar(
        int organizacionId,
        int id,
        [FromBody] EditarRolDto solicitud,
        CancellationToken ct)
    {
        var rol = await _servicio.EditarAsync(organizacionId, id, solicitud, ct);

        return Ok(rol);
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
