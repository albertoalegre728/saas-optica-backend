using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Venta
{
    public const int LongitudMaximaSerie = 20;

    public int Id { get; private set; }

    public DateTimeOffset Fecha { get; private set; }

    public DateTimeOffset? FechaEntrega { get; private set; }

    public int ClienteId { get; private set; }

    public int TrabajadorId { get; private set; }

    public int TiendaId { get; private set; }

    public int SesionCajaId { get; private set; }

    public string Serie { get; private set; } = string.Empty;

    public long Numero { get; private set; }

    public decimal Total { get; private set; }

    public EstadoOrden EstadoOrden { get; private set; }

    public bool Activo { get; private set; }

    public string? Observacion { get; private set; }

    public int? MotivoAnulacionVentaId { get; private set; }

    public string? MotivoAnulacionOtro { get; private set; }

    private Venta()
    {
    }

    public static Venta Crear(
        int clienteId,
        int trabajadorId,
        int tiendaId,
        int sesionCajaId,
        string serie,
        long numero,
        decimal total,
        DateTimeOffset? fechaEntrega,
        string? observacion,
        DateTimeOffset fecha)
    {
        if (clienteId <= 0 || trabajadorId <= 0 || tiendaId <= 0 || sesionCajaId <= 0)
        {
            throw new ReglaDeDominioException(
                "El cliente, el trabajador, la tienda y la sesión de caja son obligatorios.");
        }

        if (numero < 1)
        {
            throw new ReglaDeDominioException("El número de venta no es válido.");
        }

        if (total < 0)
        {
            throw new ReglaDeDominioException("El total de la venta no puede ser negativo.");
        }

        return new Venta
        {
            Fecha = fecha,
            FechaEntrega = fechaEntrega,
            ClienteId = clienteId,
            TrabajadorId = trabajadorId,
            TiendaId = tiendaId,
            SesionCajaId = sesionCajaId,
            Serie = NormalizarSerie(serie),
            Numero = numero,
            Total = total,
            EstadoOrden = EstadoOrden.Pendiente,
            Activo = true,
            Observacion = NormalizarOpcional(observacion)
        };
    }

    public void CambiarEstado(EstadoOrden estadoOrden)
    {
        if (!Enum.IsDefined(estadoOrden))
        {
            throw new ReglaDeDominioException("El estado de la orden no es válido.");
        }

        EstadoOrden = estadoOrden;
    }

    public void Anular(int? motivoAnulacionVentaId, string? motivoAnulacionOtro)
    {
        if (!Activo)
        {
            throw new ReglaDeDominioException("La venta ya está anulada.");
        }

        var otro = NormalizarOpcional(motivoAnulacionOtro);

        if (motivoAnulacionVentaId is null && otro is null)
        {
            throw new ReglaDeDominioException(
                "Debe indicar un motivo de anulación.");
        }

        if (motivoAnulacionVentaId is not null && otro is not null)
        {
            throw new ReglaDeDominioException(
                "Los motivos de anulación son mutuamente excluyentes.");
        }

        if (motivoAnulacionVentaId is not null && motivoAnulacionVentaId <= 0)
        {
            throw new ReglaDeDominioException(
                "El motivo de anulación no es válido.");
        }

        Activo = false;
        MotivoAnulacionVentaId = motivoAnulacionVentaId;
        MotivoAnulacionOtro = otro;
    }

    public static string NormalizarSerie(string serie)
    {
        if (string.IsNullOrWhiteSpace(serie))
        {
            throw new ReglaDeDominioException("La serie de la venta es obligatoria.");
        }

        var normalizada = serie.Trim();

        if (normalizada.Length > LongitudMaximaSerie)
        {
            throw new ReglaDeDominioException(
                $"La serie de la venta no puede superar {LongitudMaximaSerie} caracteres.");
        }

        return normalizada;
    }

    private static string? NormalizarOpcional(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
