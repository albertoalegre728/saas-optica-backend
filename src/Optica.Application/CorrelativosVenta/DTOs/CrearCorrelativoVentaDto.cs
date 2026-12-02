namespace Optica.Application.CorrelativosVenta.DTOs;

public record CrearCorrelativoVentaDto(
    int TiendaId,
    string Serie,
    long NumeroInicial);
