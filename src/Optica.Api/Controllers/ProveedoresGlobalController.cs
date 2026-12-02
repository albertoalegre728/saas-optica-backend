using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Proveedores;
using Optica.Application.Proveedores.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Platform")]
[Route("api/platform/proveedores")]
public class ProveedoresGlobalController : ControllerBase
{
    private readonly ProveedorService _servicio;

    public ProveedoresGlobalController(ProveedorService servicio)
    {
        _servicio = servicio;
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ProveedorDto>> Editar(
        int id,
        [FromBody] ActualizarProveedorDto solicitud,
        CancellationToken ct)
    {
        var proveedor = await _servicio.ActualizarMaestroAsync(id, solicitud, ct);

        return Ok(proveedor);
    }

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Desactivar(int id, CancellationToken ct)
    {
        await _servicio.DesactivarGlobalAsync(id, ct);

        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int id, CancellationToken ct)
    {
        await _servicio.ReactivarGlobalAsync(id, ct);

        return NoContent();
    }
}
