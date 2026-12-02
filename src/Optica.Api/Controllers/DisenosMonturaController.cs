using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.DisenosMontura;
using Optica.Application.DisenosMontura.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/disenos-montura")]
public class DisenosMonturaController : ControllerBase
{
    private readonly DisenoMonturaService _servicio;

    public DisenosMonturaController(DisenoMonturaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DisenoMonturaDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var disenos = await _servicio.ListarAsync(activo, ct);

        return Ok(disenos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DisenoMonturaDto>> Obtener(int id, CancellationToken ct)
    {
        var diseno = await _servicio.ObtenerAsync(id, ct);

        return Ok(diseno);
    }

    [HttpPost]
    public async Task<ActionResult<DisenoMonturaDto>> Crear(
        [FromBody] CrearDisenoMonturaDto solicitud,
        CancellationToken ct)
    {
        var diseno = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/disenos-montura/{diseno.Id}", diseno);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DisenoMonturaDto>> Editar(
        int id,
        [FromBody] ActualizarDisenoMonturaDto solicitud,
        CancellationToken ct)
    {
        var diseno = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(diseno);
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
