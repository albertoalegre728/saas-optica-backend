using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Ventas;
using Optica.Application.Ventas.DTOs;
using Optica.Domain.Enums;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/ventas")]
public class VentasController : ControllerBase
{
    private readonly VentaService _servicio;

    public VentasController(VentaService servicio)
    {
        _servicio = servicio;
    }

    [HttpPost]
    public async Task<ActionResult<VentaDto>> Registrar(
        [FromBody] RegistrarVentaDto solicitud,
        CancellationToken ct)
    {
        var venta = await _servicio.RegistrarAsync(solicitud, ct);

        return Created($"/api/ventas/{venta.Id}", venta);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<VentaDto>>> Listar(
        [FromQuery] int? tiendaId,
        [FromQuery] int? clienteId,
        [FromQuery] int? trabajadorId,
        [FromQuery] DateTimeOffset? desde,
        [FromQuery] DateTimeOffset? hasta,
        [FromQuery] EstadoOrden? estadoOrden,
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var ventas = await _servicio.ListarAsync(
            tiendaId, clienteId, trabajadorId, desde, hasta, estadoOrden, activo, ct);

        return Ok(ventas);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<VentaDto>> Obtener(int id, CancellationToken ct)
    {
        return Ok(await _servicio.ObtenerAsync(id, ct));
    }

    [HttpPatch("{id:int}/estado-orden")]
    public async Task<ActionResult<VentaDto>> CambiarEstado(
        int id, [FromBody] ActualizarEstadoOrdenDto solicitud, CancellationToken ct)
    {
        return Ok(await _servicio.CambiarEstadoAsync(id, solicitud, ct));
    }

    [HttpPatch("{id:int}/anular")]
    public async Task<ActionResult<VentaDto>> Anular(
        int id, [FromBody] AnularVentaDto solicitud, CancellationToken ct)
    {
        return Ok(await _servicio.AnularAsync(id, solicitud, ct));
    }
}
