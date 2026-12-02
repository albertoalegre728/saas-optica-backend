using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.MaterialesLuna;
using Optica.Application.MaterialesLuna.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/materiales-luna")]
public class MaterialesLunaController : ControllerBase
{
    private readonly MaterialLunaService _servicio;

    public MaterialesLunaController(MaterialLunaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MaterialLunaDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var materiales = await _servicio.ListarAsync(activo, ct);

        return Ok(materiales);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MaterialLunaDto>> Obtener(int id, CancellationToken ct)
    {
        var material = await _servicio.ObtenerAsync(id, ct);

        return Ok(material);
    }

    [HttpPost]
    public async Task<ActionResult<MaterialLunaDto>> Crear(
        [FromBody] CrearMaterialLunaDto solicitud,
        CancellationToken ct)
    {
        var material = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/materiales-luna/{material.Id}", material);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<MaterialLunaDto>> Editar(
        int id,
        [FromBody] ActualizarMaterialLunaDto solicitud,
        CancellationToken ct)
    {
        var material = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(material);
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
