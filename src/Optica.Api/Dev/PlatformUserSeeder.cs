using Optica.Application.Common.Exceptions;
using Optica.Application.PlatformUsers;
using Optica.Application.PlatformUsers.DTOs;

namespace Optica.Api.Dev;

public static class PlatformUserSeeder
{
    public const string Comando = "--seed-platform-user";

    public static async Task<int> EjecutarAsync(WebApplication app, CancellationToken ct = default)
    {
        if (!app.Environment.IsDevelopment())
        {
            app.Logger.LogError(
                "El comando {Comando} solo está permitido en el entorno Development.", Comando);
            return 1;
        }

        using var scope = app.Services.CreateScope();
        var configuracion = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        var username = configuracion["Seed:PlatformUser:Username"];
        var email = configuracion["Seed:PlatformUser:Email"];
        var password = configuracion["Seed:PlatformUser:Password"];
        var nombre = configuracion["Seed:PlatformUser:Nombre"] ?? "Administrador de plataforma";

        if (string.IsNullOrWhiteSpace(username)
            || string.IsNullOrWhiteSpace(email)
            || string.IsNullOrWhiteSpace(password))
        {
            app.Logger.LogError(
                "Faltan credenciales de seeding. Configure 'Seed:PlatformUser:Username', " +
                "'Seed:PlatformUser:Email' y 'Seed:PlatformUser:Password' mediante User Secrets " +
                "o variables de entorno.");
            return 1;
        }

        var servicio = scope.ServiceProvider.GetRequiredService<PlatformUserService>();

        try
        {
            var usuario = await servicio.CrearAsync(
                new CrearPlatformUserDto(username, email, password, nombre), ct);

            app.Logger.LogInformation(
                "PlatformUser de desarrollo creado: id={Id}, username={Username}.", usuario.Id, usuario.Username);

            return 0;
        }
        catch (ConflictoException ex)
        {
            app.Logger.LogWarning("No se creó el PlatformUser: {Mensaje}", ex.Message);
            return 0;
        }
    }
}
