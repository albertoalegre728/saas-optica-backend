using Optica.Application.Common.Exceptions;
using Optica.Application.SesionesCaja;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class SesionCajaRepositorioFake : ISesionCajaRepository
{
    private readonly List<SesionCaja> _sesiones = new();
    private int _siguienteId = 1;

    public IReadOnlyList<SesionCaja> Sesiones => _sesiones;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(SesionCaja sesion)
    {
        if (sesion.Id == 0)
        {
            sesion.AsignarId(_siguienteId++);
        }

        _sesiones.Add(sesion);
    }

    public Task<bool> ExisteAbiertaAsync(int tiendaId, CancellationToken ct = default)
    {
        return Task.FromResult(_sesiones.Any(
            s => s.TiendaId == tiendaId && s.FechaCierre is null));
    }

    public Task<SesionCaja?> ObtenerAbiertaPorTiendaAsync(
        int organizacionId, int tiendaId, CancellationToken ct = default)
    {
        return Task.FromResult(_sesiones.FirstOrDefault(
            s => s.TiendaId == tiendaId && s.FechaCierre is null));
    }

    public Task<SesionCajaConDetalles?> ObtenerAsync(
        int organizacionId, int id, CancellationToken ct = default)
    {
        var sesion = _sesiones.FirstOrDefault(s => s.Id == id);

        if (sesion is null)
        {
            return Task.FromResult<SesionCajaConDetalles?>(null);
        }

        return Task.FromResult<SesionCajaConDetalles?>(
            new SesionCajaConDetalles(sesion, Array.Empty<CierreCajaDetalle>()));
    }

    public Task<IReadOnlyList<SesionCajaConDetalles>> ListarAsync(
        int organizacionId,
        IReadOnlyCollection<int> tiendaIds,
        DateTimeOffset? desde,
        DateTimeOffset? hasta,
        bool? abierta,
        CancellationToken ct = default)
    {
        IReadOnlyList<SesionCajaConDetalles> resultado = _sesiones
            .Where(s => tiendaIds.Contains(s.TiendaId))
            .Where(s => desde is null || s.FechaApertura >= desde)
            .Where(s => hasta is null || s.FechaApertura <= hasta)
            .Where(s => abierta is null ||
                        (abierta.Value ? s.FechaCierre is null : s.FechaCierre is not null))
            .OrderByDescending(s => s.FechaApertura)
            .Select(s => new SesionCajaConDetalles(s, Array.Empty<CierreCajaDetalle>()))
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task AgregarAsync(SesionCaja sesion, CancellationToken ct = default)
    {
        sesion.AsignarId(_siguienteId++);
        _sesiones.Add(sesion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException(
                "Ya existe una sesión de caja abierta para la tienda.");
        }

        return Task.CompletedTask;
    }
}
