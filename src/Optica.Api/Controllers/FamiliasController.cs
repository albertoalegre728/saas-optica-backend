using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Familias;
using Optica.Application.Familias.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/familias")]
public class FamiliasController : ControllerBase
{
    private readonly FamiliaService _servicio;

    public FamiliasController(FamiliaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FamiliaDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var familias = await _servicio.ListarAsync(activo, ct);

        return Ok(familias);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FamiliaDto>> Obtener(int id, CancellationToken ct)
    {
        var familia = await _servicio.ObtenerAsync(id, ct);

        return Ok(familia);
    }

    [HttpPost]
    public async Task<ActionResult<FamiliaDto>> Crear(
        [FromBody] CrearFamiliaDto solicitud,
        CancellationToken ct)
    {
        var familia = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/familias/{familia.Id}", familia);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<FamiliaDto>> Editar(
        int id,
        [FromBody] ActualizarFamiliaDto solicitud,
        CancellationToken ct)
    {
        var familia = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(familia);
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
