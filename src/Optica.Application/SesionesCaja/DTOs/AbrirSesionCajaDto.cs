namespace Optica.Application.SesionesCaja.DTOs;

public record AbrirSesionCajaDto(
    int TiendaId,
    int TrabajadorId,
    decimal EfectivoApertura,
    string? Observacion);
