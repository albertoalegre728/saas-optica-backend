using Microsoft.AspNetCore.Mvc;
using Optica.Application.Authentication;
using Optica.Application.Authentication.DTOs;
using Optica.Application.PlatformAuthentication.DTOs;

namespace Optica.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly OrganizacionAuthenticationService _autenticacion;

    public AuthController(OrganizacionAuthenticationService autenticacion)
    {
        _autenticacion = autenticacion;
    }

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponseDto>> Login(
        [FromBody] LoginUsuarioDto solicitud,
        CancellationToken ct)
    {
        var token = await _autenticacion.AutenticarAsync(solicitud, ct);

        if (token is null)
        {
            return Unauthorized(new LoginErrorDto("Credenciales inválidas."));
        }

        return Ok(new LoginResponseDto(token.AccessToken, token.ExpiraEnSegundos));
    }
}
