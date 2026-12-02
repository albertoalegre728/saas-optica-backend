using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.MediosPago;
using Optica.Application.MediosPago.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/medios-pago")]
public class MediosPagoController : ControllerBase
{
    private readonly MedioPagoService _servicio;

    public MediosPagoController(MedioPagoService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MedioPagoDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        return Ok(await _servicio.ListarAsync(activo, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MedioPagoDto>> Obtener(int id, CancellationToken ct)
    {
        return Ok(await _servicio.ObtenerAsync(id, ct));
    }

    [HttpPost]
    [Authorize(Policy = "Platform")]
    public async Task<ActionResult<MedioPagoDto>> Crear(
        [FromBody] CrearMedioPagoDto solicitud, CancellationToken ct)
    {
        var medio = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/medios-pago/{medio.Id}", medio);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "Platform")]
    public async Task<ActionResult<MedioPagoDto>> Editar(
        int id, [FromBody] EditarMedioPagoDto solicitud, CancellationToken ct)
    {
        return Ok(await _servicio.EditarAsync(id, solicitud, ct));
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
