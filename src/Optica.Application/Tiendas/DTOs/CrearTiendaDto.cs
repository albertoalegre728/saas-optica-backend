namespace Optica.Application.Tiendas.DTOs;

public record CrearTiendaDto(
    string Nombre,
    string Direccion,
    string? Telefono,
    string? Celular);
