using Microsoft.AspNetCore.Mvc;
using Optica.Application.Ocupaciones;
using Optica.Application.Ocupaciones.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Route("api/ocupaciones")]
public class OcupacionesController : ControllerBase
{
    private readonly OcupacionService _servicio;

    public OcupacionesController(OcupacionService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<OcupacionDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var ocupaciones = await _servicio.ListarAsync(activo, ct);

        return Ok(ocupaciones);
    }

    [HttpPost]
    public async Task<ActionResult<OcupacionDto>> Crear(
        [FromBody] CrearOcupacionDto solicitud,
        CancellationToken ct)
    {
        var ocupacion = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/ocupaciones/{ocupacion.Id}", ocupacion);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<OcupacionDto>> Editar(
        int id,
        [FromBody] EditarOcupacionDto solicitud,
        CancellationToken ct)
    {
        var ocupacion = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(ocupacion);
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
