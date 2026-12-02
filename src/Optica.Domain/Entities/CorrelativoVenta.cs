using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class CorrelativoVenta
{
    public const int LongitudMaximaSerie = 20;

    public int Id { get; private set; }

    public int TiendaId { get; private set; }

    public string Serie { get; private set; } = string.Empty;

    public long UltimoNumero { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private CorrelativoVenta()
    {
    }

    public static CorrelativoVenta Crear(
        int tiendaId, string serie, long numeroInicial, DateTimeOffset fechaCreacion)
    {
        if (tiendaId <= 0)
        {
            throw new ReglaDeDominioException(
                "La tienda del correlativo es obligatoria.");
        }

        if (numeroInicial < 1)
        {
            throw new ReglaDeDominioException(
                "El número inicial debe ser mayor o igual a 1.");
        }

        return new CorrelativoVenta
        {
            TiendaId = tiendaId,
            Serie = NormalizarSerie(serie),
            UltimoNumero = numeroInicial - 1,
            Activo = true,
            FechaCreacion = fechaCreacion
        };
    }

    public void EditarSerie(string serie)
    {
        Serie = NormalizarSerie(serie);
    }

    public void Desactivar()
    {
        Activo = false;
    }

    public void Activar()
    {
        Activo = true;
    }

    public static string NormalizarSerie(string serie)
    {
        if (string.IsNullOrWhiteSpace(serie))
        {
            throw new ReglaDeDominioException(
                "La serie del correlativo es obligatoria.");
        }

        var normalizada = serie.Trim();

        if (normalizada.Length > LongitudMaximaSerie)
        {
            throw new ReglaDeDominioException(
                $"La serie no puede superar {LongitudMaximaSerie} caracteres.");
        }

        return normalizada;
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
