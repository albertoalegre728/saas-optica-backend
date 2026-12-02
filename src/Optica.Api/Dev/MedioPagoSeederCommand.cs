using Microsoft.Extensions.DependencyInjection;
using Optica.Application.MediosPago;

namespace Optica.Api.Dev;

public static class MedioPagoSeederCommand
{
    public const string Comando = "--seed-medios-pago";

    public static async Task<int> EjecutarAsync(
        WebApplication app, CancellationToken ct = default)
    {
        using var scope = app.Services.CreateScope();
        var seeder = scope.ServiceProvider.GetRequiredService<MedioPagoSeeder>();

        var agregados = await seeder.SembrarAsync(ct);

        app.Logger.LogInformation(
            "Carga inicial de medios de pago finalizada. Registros agregados: {Agregados}.",
            agregados);

        return 0;
    }
}
