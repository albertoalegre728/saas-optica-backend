using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.EmpresasFiscales;
using Optica.Application.EmpresasFiscales.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/organizaciones/{organizacionId:int}/empresa-fiscal")]
public class EmpresaFiscalController : ControllerBase
{
    private readonly EmpresaFiscalService _servicio;

    public EmpresaFiscalController(EmpresaFiscalService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<EmpresaFiscalDto>> Obtener(int organizacionId, CancellationToken ct)
    {
        var empresa = await _servicio.ObtenerAsync(organizacionId, ct);

        return Ok(empresa);
    }

    [HttpPost]
    public async Task<ActionResult<EmpresaFiscalDto>> Crear(
        int organizacionId,
        [FromBody] CrearEmpresaFiscalDto solicitud,
        CancellationToken ct)
    {
        var empresa = await _servicio.CrearAsync(organizacionId, solicitud, ct);

        return Created($"/api/organizaciones/{organizacionId}/empresa-fiscal", empresa);
    }

    [HttpPut]
    public async Task<ActionResult<EmpresaFiscalDto>> Editar(
        int organizacionId,
        [FromBody] EditarEmpresaFiscalDto solicitud,
        CancellationToken ct)
    {
        var empresa = await _servicio.EditarAsync(organizacionId, solicitud, ct);

        return Ok(empresa);
    }

    [HttpPatch("desactivar")]
    public async Task<IActionResult> Desactivar(int organizacionId, CancellationToken ct)
    {
        await _servicio.DesactivarAsync(organizacionId, ct);

        return NoContent();
    }

    [HttpPatch("reactivar")]
    public async Task<IActionResult> Reactivar(int organizacionId, CancellationToken ct)
    {
        await _servicio.ReactivarAsync(organizacionId, ct);

        return NoContent();
    }
}
