namespace Optica.Application.Common.Exceptions;

public class SinTiendaAsignadaException : Exception
{
    public const string CodigoError = "tienda_no_asignada";

    public SinTiendaAsignadaException(string message) : base(message)
    {
    }
}
