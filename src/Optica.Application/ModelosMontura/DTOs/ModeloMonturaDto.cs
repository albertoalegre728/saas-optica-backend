namespace Optica.Application.ModelosMontura.DTOs;

public record ModeloMonturaDto(
    int Id,
    string Nombre,
    int MarcaId,
    bool Activo,
    DateTimeOffset FechaCreacion);
