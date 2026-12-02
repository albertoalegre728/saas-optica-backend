using Microsoft.AspNetCore.Mvc;
using Optica.Application.Common.Exceptions;
using Optica.Domain.Exceptions;

namespace Optica.Api.Middleware;

public class ManejadorErroresMiddleware
{
    private readonly RequestDelegate _siguiente;
    private readonly ILogger<ManejadorErroresMiddleware> _logger;

    public ManejadorErroresMiddleware(RequestDelegate siguiente, ILogger<ManejadorErroresMiddleware> logger)
    {
        _siguiente = siguiente;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext contexto)
    {
        try
        {
            await _siguiente(contexto);
        }
        catch (Exception excepcion)
        {
            await EscribirRespuestaAsync(contexto, excepcion);
        }
    }

    private async Task EscribirRespuestaAsync(HttpContext contexto, Exception excepcion)
    {
        var (estado, titulo) = excepcion switch
        {
            NoEncontradoException => (StatusCodes.Status404NotFound, "Recurso no encontrado"),
            ConflictoException => (StatusCodes.Status409Conflict, "Conflicto"),
            AccesoDenegadoException => (StatusCodes.Status403Forbidden, "Acceso denegado"),
            SinTiendaAsignadaException => (StatusCodes.Status403Forbidden, "Sin tienda asignada"),
            ReglaDeDominioException => (StatusCodes.Status400BadRequest, "Solicitud inválida"),
            _ => (StatusCodes.Status500InternalServerError, "Error interno del servidor")
        };

        if (estado == StatusCodes.Status500InternalServerError)
        {
            _logger.LogError(excepcion, "Error no controlado al procesar la solicitud.");
        }
        else
        {
            _logger.LogWarning(excepcion, "Error de negocio: {Mensaje}", excepcion.Message);
        }

        var problema = new ProblemDetails
        {
            Status = estado,
            Title = titulo,
            Detail = estado == StatusCodes.Status500InternalServerError
                ? "Ocurrió un error inesperado."
                : excepcion.Message
        };

        if (excepcion is SinTiendaAsignadaException)
        {
            problema.Extensions["code"] = SinTiendaAsignadaException.CodigoError;
        }

        contexto.Response.StatusCode = estado;
        contexto.Response.ContentType = "application/problem+json";

        await contexto.Response.WriteAsJsonAsync(problema);
    }
}
