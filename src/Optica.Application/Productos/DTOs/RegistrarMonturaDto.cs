namespace Optica.Application.Productos.DTOs;

public record RegistrarMonturaDto(
    string Codigo,
    string Descripcion,
    int FamiliaId,
    int ModeloId,
    int DisenoId,
    string Color,
    string Genero,
    decimal PrecioCompra,
    decimal PrecioVenta,
    bool ManejaInventario,
    int? Horizontal = null,
    int? Puente = null,
    int? Longitud = null);
