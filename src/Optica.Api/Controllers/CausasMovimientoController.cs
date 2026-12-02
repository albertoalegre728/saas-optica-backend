using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.CausasMovimiento;
using Optica.Application.CausasMovimiento.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/causas-movimiento")]
public class CausasMovimientoController : ControllerBase
{
    private readonly CausaMovimientoService _servicio;

    public CausasMovimientoController(CausaMovimientoService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<CausaMovimientoDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var causas = await _servicio.ListarAsync(activo, ct);

        return Ok(causas);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<CausaMovimientoDto>> Obtener(int id, CancellationToken ct)
    {
        var causa = await _servicio.ObtenerAsync(id, ct);

        return Ok(causa);
    }

    [HttpPost]
    [Authorize(Policy = "Platform")]
    public async Task<ActionResult<CausaMovimientoDto>> Crear(
        [FromBody] CrearCausaMovimientoDto solicitud,
        CancellationToken ct)
    {
        var causa = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/causas-movimiento/{causa.Id}", causa);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "Platform")]
    public async Task<ActionResult<CausaMovimientoDto>> Editar(
        int id,
        [FromBody] EditarCausaMovimientoDto solicitud,
        CancellationToken ct)
    {
        var causa = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(causa);
    }

    [HttpPatch("{id:int}/desactivar")]
    [Authorize(Policy = "Platform")]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        await _servicio.DesactivarAsync(id, ct);

        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    [Authorize(Policy = "Platform")]
    public async Task<IActionResult> Reactivar(int id, CancellationToken ct)
    {
        await _servicio.ReactivarAsync(id, ct);

        return NoContent();
    }
}
