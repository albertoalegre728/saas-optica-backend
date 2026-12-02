namespace Optica.Application.Productos.DTOs;

public record RegistrarLenteContactoDto(
    string Codigo,
    string Descripcion,
    int FamiliaId,
    int TipoUsoId,
    decimal PrecioCompra,
    decimal PrecioVenta,
    bool ManejaInventario);
