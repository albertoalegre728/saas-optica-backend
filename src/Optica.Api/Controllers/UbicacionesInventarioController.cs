using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.UbicacionesInventario;
using Optica.Application.UbicacionesInventario.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/tiendas/{tiendaId:int}/ubicaciones-inventario")]
public class UbicacionesInventarioController : ControllerBase
{
    private readonly UbicacionInventarioService _servicio;

    public UbicacionesInventarioController(UbicacionInventarioService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UbicacionInventarioDto>>> Listar(
        int tiendaId,
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var ubicaciones = await _servicio.ListarAsync(tiendaId, activo, ct);

        return Ok(ubicaciones);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<UbicacionInventarioDto>> Obtener(
        int tiendaId, int id, CancellationToken ct)
    {
        var ubicacion = await _servicio.ObtenerAsync(tiendaId, id, ct);

        return Ok(ubicacion);
    }

    [HttpPost]
    public async Task<ActionResult<UbicacionInventarioDto>> Crear(
        int tiendaId,
        [FromBody] CrearUbicacionInventarioDto solicitud,
        CancellationToken ct)
    {
        var ubicacion = await _servicio.CrearAsync(tiendaId, solicitud, ct);

        return Created($"/api/tiendas/{tiendaId}/ubicaciones-inventario/{ubicacion.Id}", ubicacion);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<UbicacionInventarioDto>> Editar(
        int tiendaId,
        int id,
        [FromBody] EditarUbicacionInventarioDto solicitud,
        CancellationToken ct)
    {
        var ubicacion = await _servicio.EditarAsync(tiendaId, id, solicitud, ct);

        return Ok(ubicacion);
    }

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Desactivar(int tiendaId, int id, CancellationToken ct)
    {
        await _servicio.DesactivarAsync(tiendaId, id, ct);

        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int tiendaId, int id, CancellationToken ct)
    {
        await _servicio.ReactivarAsync(tiendaId, id, ct);

        return NoContent();
    }
}
