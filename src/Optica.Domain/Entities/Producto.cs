using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Producto
{
    public int Id { get; private set; }

    public string Codigo { get; private set; } = string.Empty;

    public string Descripcion { get; private set; } = string.Empty;

    public int FamiliaId { get; private set; }

    public int? LaboratorioId { get; private set; }

    public int? IdOrganizacionCreadora { get; private set; }

    public bool Activo { get; private set; }

    public DateTimeOffset FechaCreacion { get; private set; }

    private Producto()
    {
    }

    public static Producto Crear(
        string codigo,
        string descripcion,
        int familiaId,
        int? laboratorioId,
        int? idOrganizacionCreadora,
        DateTimeOffset fechaCreacion)
    {
        if (familiaId <= 0)
        {
            throw new ReglaDeDominioException("La familia del producto es obligatoria.");
        }

        if (laboratorioId is not null && laboratorioId <= 0)
        {
            throw new ReglaDeDominioException("El laboratorio del producto no es válido.");
        }

        if (idOrganizacionCreadora is not null && idOrganizacionCreadora <= 0)
        {
            throw new ReglaDeDominioException("La organización creadora del producto no es válida.");
        }

        return new Producto
        {
            Codigo = NormalizarRequerido(codigo, "El código"),
            Descripcion = NormalizarRequerido(descripcion, "La descripción"),
            FamiliaId = familiaId,
            LaboratorioId = laboratorioId,
            IdOrganizacionCreadora = idOrganizacionCreadora,
            Activo = true,
            FechaCreacion = fechaCreacion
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
