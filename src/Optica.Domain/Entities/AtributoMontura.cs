using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class AtributoMontura
{
    public int Id { get; private set; }

    public int ProductoId { get; private set; }

    public int ModeloId { get; private set; }

    public int DisenoId { get; private set; }

    public string Color { get; private set; } = string.Empty;

    public string Genero { get; private set; } = string.Empty;

    public int? Horizontal { get; private set; }

    public int? Puente { get; private set; }

    public int? Longitud { get; private set; }

    private AtributoMontura()
    {
    }

    public static AtributoMontura Crear(
        int productoId,
        int modeloId,
        int disenoId,
        string color,
        string genero,
        int? horizontal = null,
        int? puente = null,
        int? longitud = null)
    {
        if (productoId <= 0)
        {
            throw new ReglaDeDominioException("El producto de los atributos de montura es obligatorio.");
        }

        if (modeloId <= 0)
        {
            throw new ReglaDeDominioException("El modelo de la montura es obligatorio.");
        }

        if (disenoId <= 0)
        {
            throw new ReglaDeDominioException("El diseño de la montura es obligatorio.");
        }

        return new AtributoMontura
        {
            ProductoId = productoId,
            ModeloId = modeloId,
            DisenoId = disenoId,
            Color = NormalizarRequerido(color, "El color"),
            Genero = NormalizarRequerido(genero, "El género"),
            Horizontal = horizontal,
            Puente = puente,
            Longitud = longitud
        };
    }

    private static string NormalizarRequerido(string? valor, string nombreCampo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ReglaDeDominioException($"{nombreCampo} es obligatorio.");
        }

        return valor.Trim();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
