using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.TrabajadorTiendas;
using Optica.Application.TrabajadorTiendas.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/organizaciones/{organizacionId:int}")]
public class TrabajadorTiendaController : ControllerBase
{
    private readonly TrabajadorTiendaService _servicio;

    public TrabajadorTiendaController(TrabajadorTiendaService servicio)
    {
        _servicio = servicio;
    }

    [HttpPost("trabajadores/{trabajadorId:int}/tiendas")]
    public async Task<ActionResult<TrabajadorTiendaDto>> Asignar(
        int organizacionId,
        int trabajadorId,
        [FromBody] AsignarTrabajadorTiendaDto solicitud,
        CancellationToken ct)
    {
        var asignacion = await _servicio.AsignarAsync(
            organizacionId, trabajadorId, solicitud.TiendaId, solicitud.FechaInicio, ct);

        return Created(
            $"/api/organizaciones/{organizacionId}/trabajador-tiendas/{asignacion.Id}",
            asignacion);
    }

    [HttpGet("trabajadores/{trabajadorId:int}/tiendas")]
    public async Task<ActionResult<IReadOnlyList<TrabajadorTiendaDto>>> ListarTiendasDeTrabajador(
        int organizacionId,
        int trabajadorId,
        [FromQuery] bool incluirHistoricos,
        CancellationToken ct)
    {
        var asignaciones = await _servicio.ListarTiendasDeTrabajadorAsync(
            organizacionId, trabajadorId, incluirHistoricos, ct);

        return Ok(asignaciones);
    }

    [HttpGet("tiendas/{tiendaId:int}/trabajadores")]
    public async Task<ActionResult<IReadOnlyList<TrabajadorTiendaDto>>> ListarTrabajadoresDeTienda(
        int organizacionId,
        int tiendaId,
        [FromQuery] bool incluirHistoricos,
        CancellationToken ct)
    {
        var asignaciones = await _servicio.ListarTrabajadoresDeTiendaAsync(
            organizacionId, tiendaId, incluirHistoricos, ct);

        return Ok(asignaciones);
    }

    [HttpPatch("trabajador-tiendas/{id:int}/finalizar")]
    public async Task<IActionResult> Finalizar(
        int organizacionId,
        int id,
        [FromBody] FinalizarTrabajadorTiendaDto solicitud,
        CancellationToken ct)
    {
        await _servicio.FinalizarAsync(organizacionId, id, solicitud.FechaFin, ct);

        return NoContent();
    }

    [HttpPatch("trabajador-tiendas/{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.ReactivarAsync(organizacionId, id, ct);

        return NoContent();
    }
}
