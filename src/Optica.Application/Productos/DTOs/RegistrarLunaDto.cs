namespace Optica.Application.Productos.DTOs;

public record RegistrarLunaDto(
    string Codigo,
    string Descripcion,
    int FamiliaId,
    int? LaboratorioId,
    int FocalidadId,
    int DisenoLunaId,
    int TecnologiaId,
    int MaterialId,
    int IndiceRefraccionId,
    int TratamientoId,
    decimal PrecioCompra,
    decimal PrecioVenta,
    bool ManejaInventario);
