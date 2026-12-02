using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.DisenosLuna;
using Optica.Application.DisenosLuna.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/disenos-luna")]
public class DisenosLunaController : ControllerBase
{
    private readonly DisenoLunaService _servicio;

    public DisenosLunaController(DisenoLunaService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<DisenoLunaDto>>> Listar(CancellationToken ct)
    {
        return Ok(await _servicio.ListarAsync(ct));
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DisenoLunaDto>> Obtener(int id, CancellationToken ct)
    {
        return Ok(await _servicio.ObtenerAsync(id, ct));
    }

    [HttpPost]
    public async Task<ActionResult<DisenoLunaDto>> Crear(
        [FromBody] CrearDisenoLunaDto solicitud, CancellationToken ct)
    {
        var diseno = await _servicio.CrearAsync(solicitud, ct);

        return Created($"/api/disenos-luna/{diseno.Id}", diseno);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<DisenoLunaDto>> Editar(
        int id, [FromBody] ActualizarDisenoLunaDto solicitud, CancellationToken ct)
    {
        return Ok(await _servicio.EditarAsync(id, solicitud, ct));
    }
}
