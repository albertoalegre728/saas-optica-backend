using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Movimientos;
using Optica.Application.Movimientos.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/movimientos")]
public class MovimientosController : ControllerBase
{
    private readonly MovimientoService _servicio;

    public MovimientosController(MovimientoService servicio)
    {
        _servicio = servicio;
    }

    [HttpPost("ingresos")]
    public async Task<ActionResult<MovimientoDto>> RegistrarIngreso(
        [FromBody] RegistrarIngresoDto solicitud, CancellationToken ct)
    {
        var movimiento = await _servicio.RegistrarIngresoAsync(solicitud, ct);

        return Created($"/api/movimientos/{movimiento.Id}", movimiento);
    }

    [HttpPost("salidas")]
    public async Task<ActionResult<MovimientoDto>> RegistrarSalida(
        [FromBody] RegistrarSalidaDto solicitud, CancellationToken ct)
    {
        var movimiento = await _servicio.RegistrarSalidaAsync(solicitud, ct);

        return Created($"/api/movimientos/{movimiento.Id}", movimiento);
    }

    [HttpPost("transferencias")]
    public async Task<ActionResult<MovimientoDto>> RegistrarTransferencia(
        [FromBody] RegistrarTransferenciaDto solicitud, CancellationToken ct)
    {
        var movimiento = await _servicio.RegistrarTransferenciaAsync(solicitud, ct);

        return Created($"/api/movimientos/{movimiento.Id}", movimiento);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MovimientoDto>>> Listar(
        [FromQuery] int? productoId,
        [FromQuery] int? ubicacionId,
        [FromQuery] DateTimeOffset? desde,
        [FromQuery] DateTimeOffset? hasta,
        CancellationToken ct)
    {
        var movimientos = await _servicio.ListarAsync(
            productoId, ubicacionId, desde, hasta, ct);

        return Ok(movimientos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MovimientoDto>> Obtener(int id, CancellationToken ct)
    {
        var movimiento = await _servicio.ObtenerAsync(id, ct);

        return Ok(movimiento);
    }
}
