using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.ModelosMontura;
using Optica.Application.ModelosMontura.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/modelos-montura")]
public class ModelosMonturaController : ControllerBase
{
    private readonly ModeloMonturaService _servicio;

    public ModelosMonturaController(ModeloMonturaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ModeloMonturaDto>>> Listar(
        [FromQuery] bool? activo,
        [FromQuery] int? marcaId,
        CancellationToken ct)
    {
        var modelos = await _servicio.ListarAsync(activo, marcaId, ct);

        return Ok(modelos);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ModeloMonturaDto>> Obtener(int id, CancellationToken ct)
    {
        var modelo = await _servicio.ObtenerAsync(id, ct);

        return Ok(modelo);
    }

    [HttpPost]
    public async Task<ActionResult<ModeloMonturaDto>> Crear(
        [FromBody] CrearModeloMonturaDto solicitud,
        CancellationToken ct)
    {
        var modelo = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/modelos-montura/{modelo.Id}", modelo);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ModeloMonturaDto>> Editar(
        int id,
        [FromBody] ActualizarModeloMonturaDto solicitud,
        CancellationToken ct)
    {
        var modelo = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(modelo);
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
