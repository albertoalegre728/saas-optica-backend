using Optica.Application.Common.Exceptions;
using Optica.Application.UbicacionesInventario;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class UbicacionInventarioRepositorioFake : IUbicacionInventarioRepository
{
    private readonly List<UbicacionInventario> _ubicaciones = new();
    private int _siguienteId = 1;

    public IReadOnlyList<UbicacionInventario> Todas => _ubicaciones;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(UbicacionInventario ubicacion)
    {
        if (ubicacion.Id == 0)
        {
            ubicacion.AsignarId(_siguienteId++);
        }

        _ubicaciones.Add(ubicacion);
    }

    public Task<IReadOnlyList<UbicacionInventario>> ListarAsync(
        int tiendaId, bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<UbicacionInventario> resultado = _ubicaciones
            .Where(u => u.TiendaId == tiendaId)
            .Where(u => activo is null || u.Activo == activo)
            .OrderBy(u => u.Nombre)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<UbicacionInventario?> ObtenerAsync(
        int tiendaId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(
            _ubicaciones.FirstOrDefault(u => u.TiendaId == tiendaId && u.Id == id));
    }

    public Task<UbicacionInventario?> ObtenerPorIdAsync(
        int id, CancellationToken ct = default)
    {
        return Task.FromResult(_ubicaciones.FirstOrDefault(u => u.Id == id));
    }

    public Task<bool> ExisteNombreAsync(
        int tiendaId, string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var existe = _ubicaciones.Any(u =>
            u.TiendaId == tiendaId &&
            u.Nombre == nombre &&
            (excluirId is null || u.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(UbicacionInventario ubicacion, CancellationToken ct = default)
    {
        ubicacion.AsignarId(_siguienteId++);
        _ubicaciones.Add(ubicacion);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe una ubicación con el mismo nombre.");
        }

        return Task.CompletedTask;
    }
}
