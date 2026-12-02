using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class CierreCajaDetalle
{
    public int Id { get; private set; }

    public int SesionCajaId { get; private set; }

    public int MedioPagoId { get; private set; }

    public decimal Monto { get; private set; }

    private CierreCajaDetalle()
    {
    }

    public static CierreCajaDetalle Crear(
        int sesionCajaId, int medioPagoId, decimal monto)
    {
        if (sesionCajaId <= 0 || medioPagoId <= 0)
        {
            throw new ReglaDeDominioException(
                "La sesión y el medio de pago del detalle son obligatorios.");
        }

        if (monto < 0)
        {
            throw new ReglaDeDominioException("El monto del detalle no puede ser negativo.");
        }

        return new CierreCajaDetalle
        {
            SesionCajaId = sesionCajaId,
            MedioPagoId = medioPagoId,
            Monto = monto
        };
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
