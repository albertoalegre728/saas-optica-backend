using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Laboratorios;
using Optica.Application.Laboratorios.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/laboratorios")]
public class LaboratoriosController : ControllerBase
{
    private readonly LaboratorioService _servicio;

    public LaboratoriosController(LaboratorioService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LaboratorioDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var laboratorios = await _servicio.ListarAsync(activo, ct);

        return Ok(laboratorios);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<LaboratorioDto>> Obtener(int id, CancellationToken ct)
    {
        var laboratorio = await _servicio.ObtenerAsync(id, ct);

        return Ok(laboratorio);
    }

    [HttpPost]
    public async Task<ActionResult<LaboratorioDto>> Crear(
        [FromBody] CrearLaboratorioDto solicitud,
        CancellationToken ct)
    {
        var laboratorio = await _servicio.CrearAsync(solicitud.ProveedorId, ct);

        return Created($"/api/laboratorios/{laboratorio.Id}", laboratorio);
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
