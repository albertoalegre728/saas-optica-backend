using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class AtributoLuna
{
    public int Id { get; private set; }

    public int ProductoId { get; private set; }

    public int FocalidadId { get; private set; }

    public int DisenoLunaId { get; private set; }

    public int TecnologiaId { get; private set; }

    public int MaterialId { get; private set; }

    public int IndiceRefraccionId { get; private set; }

    public int TratamientoId { get; private set; }

    private AtributoLuna()
    {
    }

    public static AtributoLuna Crear(
        int productoId,
        int focalidadId,
        int disenoLunaId,
        int tecnologiaId,
        int materialId,
        int indiceRefraccionId,
        int tratamientoId)
    {
        if (productoId <= 0)
        {
            throw new ReglaDeDominioException("El producto de los atributos de luna es obligatorio.");
        }

        if (focalidadId <= 0 || disenoLunaId <= 0 || tecnologiaId <= 0 ||
            materialId <= 0 || indiceRefraccionId <= 0 || tratamientoId <= 0)
        {
            throw new ReglaDeDominioException("Todos los atributos de luna son obligatorios.");
        }

        return new AtributoLuna
        {
            ProductoId = productoId,
            FocalidadId = focalidadId,
            DisenoLunaId = disenoLunaId,
            TecnologiaId = tecnologiaId,
            MaterialId = materialId,
            IndiceRefraccionId = indiceRefraccionId,
            TratamientoId = tratamientoId
        };
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
