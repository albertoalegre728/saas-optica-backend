using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.MotivosAnulacionVenta;
using Optica.Application.MotivosAnulacionVenta.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/motivos-anulacion-venta")]
public class MotivosAnulacionVentaController : ControllerBase
{
    private readonly MotivoAnulacionVentaService _servicio;

    public MotivosAnulacionVentaController(MotivoAnulacionVentaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MotivoAnulacionVentaDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        return Ok(await _servicio.ListarAsync(activo, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MotivoAnulacionVentaDto>> Obtener(
        int id, CancellationToken ct)
    {
        return Ok(await _servicio.ObtenerAsync(id, ct));
    }

    [HttpPost]
    [Authorize(Policy = "Platform")]
    public async Task<ActionResult<MotivoAnulacionVentaDto>> Crear(
        [FromBody] CrearMotivoAnulacionVentaDto solicitud, CancellationToken ct)
    {
        var motivo = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/motivos-anulacion-venta/{motivo.Id}", motivo);
    }

    [HttpPut("{id:int}")]
    [Authorize(Policy = "Platform")]
    public async Task<ActionResult<MotivoAnulacionVentaDto>> Editar(
        int id, [FromBody] EditarMotivoAnulacionVentaDto solicitud, CancellationToken ct)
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
