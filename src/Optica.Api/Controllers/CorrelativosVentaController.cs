using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.CorrelativosVenta;
using Optica.Application.CorrelativosVenta.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/correlativos-venta")]
public class CorrelativosVentaController : ControllerBase
{
    private readonly CorrelativoVentaService _servicio;

    public CorrelativosVentaController(CorrelativoVentaService servicio)
    {
        _servicio = servicio;
    }

    [HttpPost]
    public async Task<ActionResult<CorrelativoVentaDto>> Crear(
        [FromBody] CrearCorrelativoVentaDto solicitud,
        CancellationToken ct)
    {
        var correlativo = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/correlativos-venta/{correlativo.Id}", correlativo);
    }

    [HttpGet("tienda/{tiendaId:int}")]
    public async Task<ActionResult<CorrelativoVentaDto>> ObtenerPorTienda(
        int tiendaId, CancellationToken ct)
    {
        return Ok(await _servicio.ObtenerPorTiendaAsync(tiendaId, ct));
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<CorrelativoVentaDto>> Editar(
        int id,
        [FromBody] EditarCorrelativoVentaDto solicitud,
        CancellationToken ct)
    {
        return Ok(await _servicio.EditarSerieAsync(id, solicitud, ct));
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
