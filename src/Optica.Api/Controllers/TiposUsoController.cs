using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.TiposUso;
using Optica.Application.TiposUso.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tipos-uso")]
public class TiposUsoController : ControllerBase
{
    private readonly TipoUsoService _servicio;

    public TiposUsoController(TipoUsoService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TipoUsoDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var tipos = await _servicio.ListarAsync(activo, ct);

        return Ok(tipos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<TipoUsoDto>> Obtener(int id, CancellationToken ct)
    {
        var tipoUso = await _servicio.ObtenerAsync(id, ct);

        return Ok(tipoUso);
    }

    [HttpPost]
    public async Task<ActionResult<TipoUsoDto>> Crear(
        [FromBody] CrearTipoUsoDto solicitud,
        CancellationToken ct)
    {
        var tipoUso = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/tipos-uso/{tipoUso.Id}", tipoUso);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<TipoUsoDto>> Editar(
        int id,
        [FromBody] ActualizarTipoUsoDto solicitud,
        CancellationToken ct)
    {
        var tipoUso = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(tipoUso);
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
