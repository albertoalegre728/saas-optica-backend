using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.TecnologiasLuna;
using Optica.Application.TecnologiasLuna.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tecnologias-luna")]
public class TecnologiasLunaController : ControllerBase
{
    private readonly TecnologiaLunaService _servicio;

    public TecnologiasLunaController(TecnologiaLunaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TecnologiaLunaDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var tecnologias = await _servicio.ListarAsync(activo, ct);

        return Ok(tecnologias);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TecnologiaLunaDto>> Obtener(int id, CancellationToken ct)
    {
        var tecnologia = await _servicio.ObtenerAsync(id, ct);

        return Ok(tecnologia);
    }

    [HttpPost]
    public async Task<ActionResult<TecnologiaLunaDto>> Crear(
        [FromBody] CrearTecnologiaLunaDto solicitud,
        CancellationToken ct)
    {
        var tecnologia = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/tecnologias-luna/{tecnologia.Id}", tecnologia);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TecnologiaLunaDto>> Editar(
        int id,
        [FromBody] ActualizarTecnologiaLunaDto solicitud,
        CancellationToken ct)
    {
        var tecnologia = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(tecnologia);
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
