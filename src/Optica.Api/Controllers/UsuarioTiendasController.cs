using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.Authentication;
using Optica.Application.UsuarioTiendas;
using Optica.Application.UsuarioTiendas.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Authorize(Policy = "Organizacion")]
[Route("api/usuarios/{usuarioId:int}/tiendas")]
public class UsuarioTiendasController : ControllerBase
{
    private readonly UsuarioTiendaService _servicio;
    private readonly IUsuarioContext _contexto;

    public UsuarioTiendasController(UsuarioTiendaService servicio, IUsuarioContext contexto)
    {
        _servicio = servicio;
        _contexto = contexto;
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioTiendaDto>> Asignar(
        int usuarioId,
        [FromBody] AsignarTiendaDto solicitud,
        CancellationToken ct)
    {
        if (_contexto.OrganizacionId is not int organizacionId)
        {
            return Forbid();
        }

        var asignacion = await _servicio.AsignarAsync(
            organizacionId, usuarioId, solicitud.TiendaId, ct);

        return Created(
            $"/api/usuarios/{usuarioId}/tiendas/{asignacion.TiendaId}",
            asignacion);
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UsuarioTiendaDto>>> Listar(
        int usuarioId,
        CancellationToken ct)
    {
        if (_contexto.OrganizacionId is not int organizacionId)
        {
            return Forbid();
        }

        var asignaciones = await _servicio.ListarAsync(organizacionId, usuarioId, ct);

        return Ok(asignaciones);
    }

    [HttpDelete("{tiendaId:int}")]
    public async Task<IActionResult> Retirar(int usuarioId, int tiendaId, CancellationToken ct)
    {
        if (_contexto.OrganizacionId is not int organizacionId)
        {
            return Forbid();
        }

        await _servicio.RetirarAsync(organizacionId, usuarioId, tiendaId, ct);

        return NoContent();
    }
}
