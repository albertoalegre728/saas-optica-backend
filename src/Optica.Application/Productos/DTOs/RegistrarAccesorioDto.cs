namespace Optica.Application.Productos.DTOs;

public record RegistrarAccesorioDto(
    string Codigo,
    string Descripcion,
    int FamiliaId,
    decimal PrecioCompra,
    decimal PrecioVenta,
    bool ManejaInventario);
