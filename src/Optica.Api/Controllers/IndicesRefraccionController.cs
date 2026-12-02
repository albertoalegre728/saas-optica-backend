using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.IndicesRefraccion;
using Optica.Application.IndicesRefraccion.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/indices-refraccion")]
public class IndicesRefraccionController : ControllerBase
{
    private readonly IndiceRefraccionService _servicio;

    public IndicesRefraccionController(IndiceRefraccionService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IndiceRefraccionDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var indices = await _servicio.ListarAsync(activo, ct);

        return Ok(indices);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<IndiceRefraccionDto>> Obtener(int id, CancellationToken ct)
    {
        var indice = await _servicio.ObtenerAsync(id, ct);

        return Ok(indice);
    }

    [HttpPost]
    public async Task<ActionResult<IndiceRefraccionDto>> Crear(
        [FromBody] CrearIndiceRefraccionDto solicitud,
        CancellationToken ct)
    {
        var indice = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/indices-refraccion/{indice.Id}", indice);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<IndiceRefraccionDto>> Editar(
        int id,
        [FromBody] ActualizarIndiceRefraccionDto solicitud,
        CancellationToken ct)
    {
        var indice = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(indice);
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
