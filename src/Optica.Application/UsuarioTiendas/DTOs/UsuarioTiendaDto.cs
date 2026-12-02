namespace Optica.Application.UsuarioTiendas.DTOs;

public record UsuarioTiendaDto(
    int Id,
    int UsuarioId,
    int TiendaId,
    DateTimeOffset FechaCreacion);
