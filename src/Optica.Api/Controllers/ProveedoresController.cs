using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Proveedores;
using Optica.Application.Proveedores.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/organizaciones/{organizacionId:int}/proveedores")]
public class ProveedoresController : ControllerBase
{
    private readonly ProveedorService _servicio;

    public ProveedoresController(ProveedorService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ProveedorDto>>> Listar(
        int organizacionId,
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var proveedores = await _servicio.ListarAsync(organizacionId, activo, ct);

        return Ok(proveedores);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ProveedorDto>> Obtener(int organizacionId, int id, CancellationToken ct)
    {
        var proveedor = await _servicio.ObtenerAsync(organizacionId, id, ct);

        return Ok(proveedor);
    }

    [HttpPost]
    public async Task<ActionResult<ProveedorDto>> CrearOAsociar(
        int organizacionId,
        [FromBody] CrearProveedorDto solicitud,
        CancellationToken ct)
    {
        var proveedor = await _servicio.CrearOAsociarAsync(organizacionId, solicitud, ct);

        return Created($"/api/organizaciones/{organizacionId}/proveedores/{proveedor.Id}", proveedor);
    }

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> DesactivarAsociacion(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.DesactivarAsociacionAsync(organizacionId, id, ct);

        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    public async Task<IActionResult> ReactivarAsociacion(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.ReactivarAsociacionAsync(organizacionId, id, ct);

        return NoContent();
    }
}
