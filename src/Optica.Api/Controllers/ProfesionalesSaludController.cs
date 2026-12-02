using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.ProfesionalesSalud;
using Optica.Application.ProfesionalesSalud.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/organizaciones/{organizacionId:int}/profesionales-salud")]
public class ProfesionalesSaludController : ControllerBase
{
    private readonly ProfesionalSaludService _servicio;

    public ProfesionalesSaludController(ProfesionalSaludService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProfesionalSaludDto>>> Listar(
        int organizacionId,
        [FromQuery] bool incluirInactivos,
        CancellationToken ct)
    {
        var profesionales = await _servicio.ListarAsync(organizacionId, incluirInactivos, ct);

        return Ok(profesionales);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProfesionalSaludDto>> Obtener(int organizacionId, int id, CancellationToken ct)
    {
        var profesional = await _servicio.ObtenerAsync(organizacionId, id, ct);

        return Ok(profesional);
    }

    [HttpPost]
    public async Task<ActionResult<ProfesionalSaludDto>> Crear(
        int organizacionId,
        [FromBody] CrearProfesionalSaludDto solicitud,
        CancellationToken ct)
    {
        var profesional = await _servicio.CrearAsync(organizacionId, solicitud.TrabajadorId, ct);

        return Created($"/api/organizaciones/{organizacionId}/profesionales-salud/{profesional.Id}", profesional);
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
