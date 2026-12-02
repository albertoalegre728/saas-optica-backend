namespace Optica.Application.Tiendas.DTOs;

public record EditarTiendaDto(
    string Nombre,
    string Direccion,
    string? Telefono,
    string? Celular);
