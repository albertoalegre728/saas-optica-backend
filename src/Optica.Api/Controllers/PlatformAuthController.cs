using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Optica.Application.PlatformAuthentication;
using Optica.Application.PlatformAuthentication.DTOs;
using Optica.Application.PlatformUsers;
using Optica.Application.PlatformUsers.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Route("api/platform/auth")]
public class PlatformAuthController : ControllerBase
{
    private readonly PlatformAuthenticationService _autenticacion;
    private readonly PlatformUserService _usuarios;

    public PlatformAuthController(
        PlatformAuthenticationService autenticacion,
        PlatformUserService usuarios)
    {
        _autenticacion = autenticacion;
        _usuarios = usuarios;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login(
        [FromBody] LoginPlatformUserDto solicitud,
        CancellationToken ct)
    {
        var token = await _autenticacion.AutenticarAsync(solicitud, ct);

        if (token is null)
        {
            return Unauthorized(new LoginErrorDto("Credenciales inválidas."));
        }

        return Ok(new LoginResponseDto(token.AccessToken, token.ExpiraEnSegundos));
    }

    [Authorize(Policy = "Platform")]
    [HttpGet("me")]
    public async Task<ActionResult<PlatformUserDto>> Me(CancellationToken ct)
    {
        var identificador = User.FindFirst("sub")?.Value;

        if (!int.TryParse(identificador, out var id))
        {
            return Unauthorized();
        }

        var usuario = await _usuarios.ObtenerPorIdAsync(id, ct);

        return Ok(usuario);
    }
}
