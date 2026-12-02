using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.MarcasMontura;
using Optica.Application.MarcasMontura.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/marcas-montura")]
public class MarcasMonturaController : ControllerBase
{
    private readonly MarcaMonturaService _servicio;

    public MarcasMonturaController(MarcaMonturaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MarcaMonturaDto>>> Listar(
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var marcas = await _servicio.ListarAsync(activo, ct);

        return Ok(marcas);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<MarcaMonturaDto>> Obtener(int id, CancellationToken ct)
    {
        var marca = await _servicio.ObtenerAsync(id, ct);

        return Ok(marca);
    }

    [HttpPost]
    public async Task<ActionResult<MarcaMonturaDto>> Crear(
        [FromBody] CrearMarcaMonturaDto solicitud,
        CancellationToken ct)
    {
        var marca = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/marcas-montura/{marca.Id}", marca);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<MarcaMonturaDto>> Editar(
        int id,
        [FromBody] ActualizarMarcaMonturaDto solicitud,
        CancellationToken ct)
    {
        var marca = await _servicio.EditarAsync(id, solicitud, ct);

        return Ok(marca);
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
