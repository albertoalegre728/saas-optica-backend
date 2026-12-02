using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.TratamientosLuna;
using Optica.Application.TratamientosLuna.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tratamientos-luna")]
public class TratamientosLunaController : ControllerBase
{
    private readonly TratamientoLunaService _servicio;

    public TratamientosLunaController(TratamientoLunaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TratamientoLunaDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var tratamientos = await _servicio.ListarAsync(activo, ct);

        return Ok(tratamientos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TratamientoLunaDto>> Obtener(int id, CancellationToken ct)
    {
        var tratamiento = await _servicio.ObtenerAsync(id, ct);

        return Ok(tratamiento);
    }

    [HttpPost]
    public async Task<ActionResult<TratamientoLunaDto>> Crear(
        [FromBody] CrearTratamientoLunaDto solicitud,
        CancellationToken ct)
    {
        var tratamiento = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/tratamientos-luna/{tratamiento.Id}", tratamiento);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TratamientoLunaDto>> Editar(
        int id,
        [FromBody] ActualizarTratamientoLunaDto solicitud,
        CancellationToken ct)
    {
        var tratamiento = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(tratamiento);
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
