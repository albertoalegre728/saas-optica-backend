using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Optica.Application.PlatformAuthentication;

namespace Optica.Infrastructure.Authentication;

public static class AuthenticationExtensions
{
    public static IServiceCollection AddPlatformAuthentication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var seccion = configuration.GetSection(JwtOptions.SectionName);

        services.Configure<JwtOptions>(seccion);

        var options = seccion.Get<JwtOptions>() ?? new JwtOptions();

        services
            .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.MapInboundClaims = false;
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Issuer,
                    ValidateAudience = true,
                    ValidAudience = options.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = CrearClaveValidacion(options.SecretKey),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.Zero
                };
            });

        services.AddAuthorization();
        services.AddSingleton<ITokenGenerator, JwtTokenGenerator>();

        return services;
    }

    private static SymmetricSecurityKey? CrearClaveValidacion(string secretKey)
    {
        return string.IsNullOrWhiteSpace(secretKey)
            ? null
            : new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secretKey));
    }
}
