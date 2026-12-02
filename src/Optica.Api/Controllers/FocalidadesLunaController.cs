using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.FocalidadesLuna;
using Optica.Application.FocalidadesLuna.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/focalidades-luna")]
public class FocalidadesLunaController : ControllerBase
{
    private readonly FocalidadLunaService _servicio;

    public FocalidadesLunaController(FocalidadLunaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FocalidadLunaDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var focalidades = await _servicio.ListarAsync(activo, ct);

        return Ok(focalidades);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FocalidadLunaDto>> Obtener(int id, CancellationToken ct)
    {
        var focalidad = await _servicio.ObtenerAsync(id, ct);

        return Ok(focalidad);
    }

    [HttpPost]
    public async Task<ActionResult<FocalidadLunaDto>> Crear(
        [FromBody] CrearFocalidadLunaDto solicitud,
        CancellationToken ct)
    {
        var focalidad = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/focalidades-luna/{focalidad.Id}", focalidad);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<FocalidadLunaDto>> Editar(
        int id,
        [FromBody] ActualizarFocalidadLunaDto solicitud,
        CancellationToken ct)
    {
        var focalidad = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(focalidad);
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
