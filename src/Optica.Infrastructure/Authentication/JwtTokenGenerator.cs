using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Optica.Application.PlatformAuthentication;
using Optica.Domain.Entities;

namespace Optica.Infrastructure.Authentication;

public class JwtTokenGenerator : ITokenGenerator
{
    private const string ScopeClaim = "scope";
    private const string OrganizacionIdClaim = "organizacion_id";
    private const string TiendaIdClaim = "tienda_id";
    private const string PlatformScope = "platform";
    private const string OrganizacionScope = "organizacion";
    private const int MinimumSecretKeyBytes = 32;

    private readonly JwtOptions _options;

    public JwtTokenGenerator(IOptions<JwtOptions> options)
    {
        _options = options.Value;
    }

    public TokenAcceso Generar(PlatformUser usuario)
    {
        return GenerarToken(usuario.Id, PlatformScope, organizacionId: null, tiendaId: null);
    }

    public TokenAcceso Generar(Usuario usuario)
    {
        return GenerarToken(usuario.Id, OrganizacionScope, usuario.OrganizacionId, tiendaId: null);
    }

    public TokenAcceso Generar(Usuario usuario, int tiendaId)
    {
        return GenerarToken(usuario.Id, OrganizacionScope, usuario.OrganizacionId, tiendaId);
    }

    private TokenAcceso GenerarToken(
        int usuarioId, string scope, int? organizacionId, int? tiendaId)
    {
        var clave = ObtenerClaveFirma();
        var credenciales = new SigningCredentials(clave, SecurityAlgorithms.HmacSha256);

        var ahora = DateTime.UtcNow;
        var expira = ahora.AddMinutes(_options.ExpirationMinutes);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuarioId.ToString()),
            new(ScopeClaim, scope)
        };

        if (organizacionId is not null)
        {
            claims.Add(new Claim(OrganizacionIdClaim, organizacionId.Value.ToString()));
        }

        if (tiendaId is not null)
        {
            claims.Add(new Claim(TiendaIdClaim, tiendaId.Value.ToString()));
        }

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: ahora,
            expires: expira,
            signingCredentials: credenciales);

        var accessToken = new JwtSecurityTokenHandler().WriteToken(token);

        return new TokenAcceso(accessToken, _options.ExpirationMinutes * 60);
    }

    private SymmetricSecurityKey ObtenerClaveFirma()
    {
        if (string.IsNullOrWhiteSpace(_options.SecretKey))
        {
            throw new InvalidOperationException(
                "No se configuró 'Jwt:SecretKey'. Configure la clave por User Secrets o variables de entorno.");
        }

        var bytes = Encoding.UTF8.GetBytes(_options.SecretKey);

        if (bytes.Length < MinimumSecretKeyBytes)
        {
            throw new InvalidOperationException(
                $"La clave 'Jwt:SecretKey' debe tener al menos {MinimumSecretKeyBytes} bytes para HMAC-SHA256.");
        }

        return new SymmetricSecurityKey(bytes);
    }
}
