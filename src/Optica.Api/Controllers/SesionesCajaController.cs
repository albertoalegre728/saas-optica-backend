using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.SesionesCaja;
using Optica.Application.SesionesCaja.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/sesiones-caja")]
public class SesionesCajaController : ControllerBase
{
    private readonly SesionCajaService _servicio;

    public SesionesCajaController(SesionCajaService servicio)
    {
        _servicio = servicio;
    }

    [HttpPost]
    public async Task<ActionResult<SesionCajaDto>> Abrir(
        [FromBody] AbrirSesionCajaDto solicitud,
        CancellationToken ct)
    {
        var sesion = await _servicio.AbrirAsync(solicitud, ct);

        return Created($"/api/sesiones-caja/{sesion.Id}", sesion);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<SesionCajaDto>>> Listar(
        [FromQuery] int? tiendaId,
        [FromQuery] DateTimeOffset? desde,
        [FromQuery] DateTimeOffset? hasta,
        [FromQuery] bool? abierta,
        CancellationToken ct)
    {
        var sesiones = await _servicio.ListarAsync(tiendaId, desde, hasta, abierta, ct);

        return Ok(sesiones);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<SesionCajaDto>> Obtener(int id, CancellationToken ct)
    {
        var sesion = await _servicio.ObtenerAsync(id, ct);

        return Ok(sesion);
    }
}
