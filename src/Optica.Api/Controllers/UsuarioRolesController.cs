using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.UsuarioRoles;
using Optica.Application.UsuarioRoles.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Platform")]
[Route("api/organizaciones/{organizacionId:int}")]
public class UsuarioRolesController : ControllerBase
{
    private readonly UsuarioRolService _servicio;

    public UsuarioRolesController(UsuarioRolService servicio)
    {
        _servicio = servicio;
    }

    [HttpPost("usuarios/{usuarioId:int}/roles")]
    public async Task<ActionResult<UsuarioRolDto>> Asignar(
        int organizacionId,
        int usuarioId,
        [FromBody] AsignarRolDto solicitud,
        CancellationToken ct)
    {
        var asignacion = await _servicio.AsignarAsync(organizacionId, usuarioId, solicitud.RolId, ct);

        return Created(
            $"/api/organizaciones/{organizacionId}/usuarios/{usuarioId}/roles/{asignacion.RolId}",
            asignacion);
    }

    [HttpGet("usuarios/{usuarioId:int}/roles")]
    public async Task<ActionResult<IReadOnlyList<UsuarioRolDto>>> ListarRolesDeUsuario(
        int organizacionId,
        int usuarioId,
        [FromQuery] bool incluirInactivos,
        CancellationToken ct)
    {
        var asignaciones = await _servicio.ListarRolesDeUsuarioAsync(organizacionId, usuarioId, incluirInactivos, ct);

        return Ok(asignaciones);
    }

    [HttpDelete("usuarios/{usuarioId:int}/roles/{rolId:int}")]
    public async Task<IActionResult> Retirar(int organizacionId, int usuarioId, int rolId, CancellationToken ct)
    {
        await _servicio.RetirarAsync(organizacionId, usuarioId, rolId, ct);

        return NoContent();
    }

    [HttpGet("roles/{rolId:int}/usuarios")]
    public async Task<ActionResult<IReadOnlyList<UsuarioRolDto>>> ListarUsuariosDeRol(
        int organizacionId,
        int rolId,
        CancellationToken ct)
    {
        var asignaciones = await _servicio.ListarUsuariosDeRolAsync(organizacionId, rolId, ct);

        return Ok(asignaciones);
    }
}
