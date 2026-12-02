using Optica.Domain.Entities;

namespace Optica.Application.MediosPago;

public class MedioPagoSeeder
{
    public static readonly IReadOnlyList<string> NombresIniciales = new[]
    {
        "EFECTIVO",
        "VISA DEBITO",
        "VISA CREDITO",
        "MASTER CARD DEBITO",
        "MASTER CARD CREDITO",
        "AMEX DEBITO",
        "AMEX CREDITO",
        "DINERS CREDITO",
        "DINERS DEBITO",
        "TRANSFERENCIA",
        "YAPE",
        "PLIN",
        "IZIPAY"
    };

    private readonly IMedioPagoRepository _repositorio;

    public MedioPagoSeeder(IMedioPagoRepository repositorio)
    {
        _repositorio = repositorio;
    }

    public async Task<int> SembrarAsync(CancellationToken ct = default)
    {
        var agregados = 0;

        foreach (var nombre in NombresIniciales)
        {
            if (await _repositorio.ExisteNombreAsync(nombre, null, ct))
            {
                continue;
            }

            await _repositorio.AgregarAsync(
                MedioPago.Crear(nombre, DateTimeOffset.UtcNow), ct);
            agregados++;
        }

        if (agregados > 0)
        {
            await _repositorio.GuardarCambiosAsync(ct);
        }

        return agregados;
    }
}
