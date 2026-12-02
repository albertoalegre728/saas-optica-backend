using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Tiendas;
using Optica.Application.Tiendas.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/organizaciones/{organizacionId:int}/tiendas")]
public class TiendasController : ControllerBase
{
    private readonly TiendaService _servicio;

    public TiendasController(TiendaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TiendaDto>>> Listar(
        int organizacionId,
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var tiendas = await _servicio.ListarAsync(organizacionId, activo, ct);

        return Ok(tiendas);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TiendaDto>> Obtener(int organizacionId, int id, CancellationToken ct)
    {
        var tienda = await _servicio.ObtenerAsync(organizacionId, id, ct);

        return Ok(tienda);
    }

    [HttpPost]
    public async Task<ActionResult<TiendaDto>> Crear(
        int organizacionId,
        [FromBody] CrearTiendaDto solicitud,
        CancellationToken ct)
    {
        var tienda = await _servicio.CrearAsync(organizacionId, solicitud, ct);

        return Created($"/api/organizaciones/{organizacionId}/tiendas/{tienda.Id}", tienda);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TiendaDto>> Editar(
        int organizacionId,
        int id,
        [FromBody] EditarTiendaDto solicitud,
        CancellationToken ct)
    {
        var tienda = await _servicio.EditarAsync(organizacionId, id, solicitud, ct);

        return Ok(tienda);
    }

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Desactivar(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.DesactivarAsync(organizacionId, id, ct);

        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.ReactivarAsync(organizacionId, id, ct);

        return NoContent();
    }
}
