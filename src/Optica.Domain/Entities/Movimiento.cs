using Optica.Domain.Enums;
using Optica.Domain.Exceptions;

namespace Optica.Domain.Entities;

public class Movimiento
{
    public int Id { get; private set; }

    public int OrganizacionId { get; private set; }

    public DateTimeOffset FechaHora { get; private set; }

    public TipoMovimiento TipoMovimiento { get; private set; }

    public int CausaId { get; private set; }

    public int TrabajadorId { get; private set; }

    public int UsuarioId { get; private set; }

    public string? DocumentoOrigenTipo { get; private set; }

    public int? DocumentoOrigenId { get; private set; }

    public string? Observacion { get; private set; }

    private Movimiento()
    {
    }

    public static Movimiento Crear(
        int organizacionId,
        TipoMovimiento tipoMovimiento,
        int causaId,
        int trabajadorId,
        int usuarioId,
        string? documentoOrigenTipo,
        int? documentoOrigenId,
        string? observacion,
        DateTimeOffset fechaHora)
    {
        if (organizacionId <= 0)
        {
            throw new ReglaDeDominioException("La organización del movimiento es obligatoria.");
        }

        if (!Enum.IsDefined(tipoMovimiento))
        {
            throw new ReglaDeDominioException("El tipo de movimiento no es válido.");
        }

        if (causaId <= 0 || trabajadorId <= 0 || usuarioId <= 0)
        {
            throw new ReglaDeDominioException(
                "La causa, el trabajador y el usuario del movimiento son obligatorios.");
        }

        var (tipoDocumento, documentoId) = NormalizarDocumentoOrigen(
            documentoOrigenTipo, documentoOrigenId);

        return new Movimiento
        {
            OrganizacionId = organizacionId,
            FechaHora = fechaHora,
            TipoMovimiento = tipoMovimiento,
            CausaId = causaId,
            TrabajadorId = trabajadorId,
            UsuarioId = usuarioId,
            DocumentoOrigenTipo = tipoDocumento,
            DocumentoOrigenId = documentoId,
            Observacion = NormalizarOpcional(observacion)
        };
    }

    private static (string? Tipo, int? Id) NormalizarDocumentoOrigen(
        string? tipo, int? documentoId)
    {
        var tipoNormalizado = NormalizarOpcional(tipo);

        if (tipoNormalizado is null && documentoId is null)
        {
            return (null, null);
        }

        if (tipoNormalizado is null || documentoId is null)
        {
            throw new ReglaDeDominioException(
                "El tipo y el identificador del documento de origen deben proporcionarse juntos.");
        }

        if (documentoId <= 0)
        {
            throw new ReglaDeDominioException(
                "El identificador del documento de origen no es válido.");
        }

        return (tipoNormalizado, documentoId);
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
