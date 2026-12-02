using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Clientes;
using Optica.Application.Clientes.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/organizaciones/{organizacionId:int}/clientes")]
public class ClientesController : ControllerBase
{
    private readonly ClienteService _servicio;

    public ClientesController(ClienteService servicio)
    {
        _servicio = servicio;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ClienteDto>>> Listar(
        int organizacionId,
        [FromQuery] bool? activo,
        CancellationToken ct)
    {
        var clientes = await _servicio.ListarAsync(organizacionId, activo, ct);

        return Ok(clientes);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ClienteDto>> Obtener(int organizacionId, int id, CancellationToken ct)
    {
        var cliente = await _servicio.ObtenerAsync(organizacionId, id, ct);

        return Ok(cliente);
    }

    [HttpPost]
    public async Task<ActionResult<ClienteDto>> Crear(
        int organizacionId,
        [FromBody] CrearClienteDto solicitud,
        CancellationToken ct)
    {
        var cliente = await _servicio.CrearAsync(organizacionId, solicitud, ct);

        return Created($"/api/organizaciones/{organizacionId}/clientes/{cliente.Id}", cliente);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<ClienteDto>> Editar(
        int organizacionId,
        int id,
        [FromBody] EditarClienteDto solicitud,
        CancellationToken ct)
    {
        var cliente = await _servicio.EditarAsync(organizacionId, id, solicitud, ct);

        return Ok(cliente);
    }

    [HttpPatch("{id:int}/desactivar")]
    public async Task<IActionResult> Desactivar(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.DesactivarAsync(organizacionId, id, ct);

        return NoContent();
    }

    [HttpPatch("{id:int}/reactivar")]
    public async Task<IActionResult> Reactivar(int organizacionId, int id, CancellationToken ct)
    {
        await _servicio.ReactivarAsync(organizacionId, id, ct);

        return NoContent();
    }
}
