using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class SesionCaja
{
    public int Id { get; private set; }

    public int TiendaId { get; private set; }

    public DateTimeOffset FechaApertura { get; private set; }

    public DateTimeOffset? FechaCierre { get; private set; }

    public decimal EfectivoApertura { get; private set; }

    public decimal? EfectivoContado { get; private set; }

    public int TrabajadorId { get; private set; }

    public int UsuarioAperturaId { get; private set; }

    public int? UsuarioCierreId { get; private set; }

    public string? Observacion { get; private set; }

    private SesionCaja()
    {
    }

    public static SesionCaja Abrir(
        int tiendaId,
        int trabajadorId,
        int usuarioAperturaId,
        decimal efectivoApertura,
        string? observacion,
        DateTimeOffset fechaApertura)
    {
        if (tiendaId <= 0 || trabajadorId <= 0 || usuarioAperturaId <= 0)
        {
            throw new ReglaDeDominioException(
                "La tienda, el trabajador y el usuario de apertura son obligatorios.");
        }

        if (efectivoApertura < 0)
        {
            throw new ReglaDeDominioException("El efectivo de apertura no puede ser negativo.");
        }

        return new SesionCaja
        {
            TiendaId = tiendaId,
            FechaApertura = fechaApertura,
            FechaCierre = null,
            EfectivoApertura = efectivoApertura,
            EfectivoContado = null,
            TrabajadorId = trabajadorId,
            UsuarioAperturaId = usuarioAperturaId,
            UsuarioCierreId = null,
            Observacion = NormalizarOpcional(observacion)
        };
    }

    public void Cerrar(
        DateTimeOffset fechaCierre,
        int usuarioCierreId,
        decimal? efectivoContado = null)
    {
        if (FechaCierre is not null)
        {
            throw new ReglaDeDominioException("La sesión de caja ya está cerrada.");
        }

        if (usuarioCierreId <= 0)
        {
            throw new ReglaDeDominioException("El usuario de cierre es obligatorio.");
        }

        if (fechaCierre < FechaApertura)
        {
            throw new ReglaDeDominioException(
                "La fecha de cierre no puede ser anterior a la fecha de apertura.");
        }

        if (efectivoContado is not null && efectivoContado < 0)
        {
            throw new ReglaDeDominioException(
                "El efectivo contado no puede ser negativo.");
        }

        FechaCierre = fechaCierre;
        UsuarioCierreId = usuarioCierreId;
        EfectivoContado = efectivoContado;
    }

    private static string? NormalizarOpcional(string? valor)
    {
        return string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();
    }

    internal void AsignarId(int id)
    {
        Id = id;
    }
}
