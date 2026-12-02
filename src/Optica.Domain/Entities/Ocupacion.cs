using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Ocupacion
{
    public int Id { get; private set; }

    public string Nombre { get; private set; } = string.Empty;

    public bool Activo { get; private set; }

    private Ocupacion()
    {
    }

    private Ocupacion(string nombre)
    {
        Nombre = nombre;
        Activo = true;
    }

    public static Ocupacion Crear(string nombre)
    {
        return new Ocupacion(NormalizarNombre(nombre));
    }

    public void CambiarNombre(string nombre)
    {
        Nombre = NormalizarNombre(nombre);
    }

    public void Desactivar()
    {
        Activo = false;
    }

    public void Activar()
    {
        Activo = true;
    }

    public static string NormalizarNombre(string nombre)
    {
        if (string.IsNullOrWhiteSpace(nombre))
        {
            throw new ReglaDeDominioException("El nombre de la ocupación es obligatorio.");
        }

        return nombre.Trim();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
