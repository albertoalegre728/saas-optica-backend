using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Usuarios;
using Optica.Application.Usuarios.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Platform")]
[Route("api/organizaciones/{organizacionId:int}/usuarios")]
public class UsuariosController : ControllerBase
{
    private readonly UsuarioService _servicio;

    public UsuariosController(UsuarioService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UsuarioDto>>> Listar(
        int organizacionId,
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var usuarios = await _servicio.ListarAsync(organizacionId, activo, ct);

        return Ok(usuarios);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UsuarioDto>> Obtener(int organizacionId, int id, CancellationToken ct)
    {
        var usuario = await _servicio.ObtenerAsync(organizacionId, id, ct);

        return Ok(usuario);
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioDto>> Crear(
        int organizacionId,
        [FromBody] CrearUsuarioDto solicitud,
        CancellationToken ct)
    {
        var usuario = await _servicio.CrearAsync(organizacionId, solicitud, ct);

        return Created($"/api/organizaciones/{organizacionId}/usuarios/{usuario.Id}", usuario);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UsuarioDto>> Editar(
        int organizacionId,
        int id,
        [FromBody] EditarUsuarioDto solicitud,
        CancellationToken ct)
    {
        var usuario = await _servicio.EditarAsync(organizacionId, id, solicitud, ct);

        return Ok(usuario);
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

    [HttpPatch("{id:int}/password")]
    public async Task<IActionResult> CambiarPassword(
        int organizacionId,
        int id,
        [FromBody] CambiarPasswordDto solicitud,
        CancellationToken ct)
    {
        await _servicio.CambiarPasswordAsync(organizacionId, id, solicitud, ct);

        return NoContent();
    }
}
