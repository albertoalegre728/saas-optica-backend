using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Trabajadores;
using Optica.Application.Trabajadores.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/organizaciones/{organizacionId:int}/trabajadores")]
public class TrabajadoresController : ControllerBase
{
    private readonly TrabajadorService _servicio;

    public TrabajadoresController(TrabajadorService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TrabajadorDto>>> Listar(
        int organizacionId,
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var trabajadores = await _servicio.ListarAsync(organizacionId, activo, ct);

        return Ok(trabajadores);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TrabajadorDto>> Obtener(int organizacionId, int id, CancellationToken ct)
    {
        var trabajador = await _servicio.ObtenerAsync(organizacionId, id, ct);

        return Ok(trabajador);
    }

    [HttpPost]
    public async Task<ActionResult<TrabajadorDto>> Crear(
        int organizacionId,
        [FromBody] CrearTrabajadorDto solicitud,
        CancellationToken ct)
    {
        var trabajador = await _servicio.CrearAsync(organizacionId, solicitud, ct);

        return Created($"/api/organizaciones/{organizacionId}/trabajadores/{trabajador.Id}", trabajador);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TrabajadorDto>> Editar(
        int organizacionId,
        int id,
        [FromBody] EditarTrabajadorDto solicitud,
        CancellationToken ct)
    {
        var trabajador = await _servicio.EditarAsync(organizacionId, id, solicitud, ct);

        return Ok(trabajador);
    }

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Desactivar(
        int organizacionId,
        int id,
        [FromBody] DesactivarTrabajadorDto solicitud,
        CancellationToken ct)
    {
        await _servicio.DesactivarAsync(organizacionId, id, solicitud.FechaCese, ct);

        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.ReactivarAsync(organizacionId, id, ct);

        return NoContent();
    }

    [HttpPut("{id:int}/usuario")]
    public async Task<ActionResult<TrabajadorDto>> AsociarUsuario(
        int organizacionId,
        int id,
        [FromBody] AsociarUsuarioDto solicitud,
        CancellationToken ct)
    {
        var trabajador = await _servicio.AsociarUsuarioAsync(organizacionId, id, solicitud.UsuarioId, ct);

        return Ok(trabajador);
    }

    [HttpDelete("{id:int}/usuario")]
    public async Task<IActionResult> DesasociarUsuario(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.DesasociarUsuarioAsync(organizacionId, id, ct);

        return NoContent();
    }
}
