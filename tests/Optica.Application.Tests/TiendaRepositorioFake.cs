using Optica.Application.Common.Exceptions;
using Optica.Application.Tiendas;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class TiendaRepositorioFake : ITiendaRepository
{
    private readonly List<Tienda> _tiendas = new();
    private int _siguienteId = 1;

    public IReadOnlyList<Tienda> Todos => _tiendas;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(Tienda tienda)
    {
        if (tienda.Id == 0)
        {
            tienda.AsignarId(_siguienteId++);
        }

        _tiendas.Add(tienda);
    }

    public Task<IReadOnlyList<Tienda>> ListarAsync(int organizacionId, bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<Tienda> resultado = _tiendas
            .Where(t => t.OrganizacionId == organizacionId)
            .Where(t => activo is null || t.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<Tienda?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(
            _tiendas.FirstOrDefault(t => t.Id == id && t.OrganizacionId == organizacionId));
    }

    public Task<bool> ExisteNombreAsync(
        int organizacionId, string nombre, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = nombre.Trim().ToLowerInvariant();
        var existe = _tiendas.Any(t =>
            t.OrganizacionId == organizacionId &&
            t.Nombre.ToLowerInvariant() == normalizado &&
            (excluirId is null || t.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(Tienda tienda, CancellationToken ct = default)
    {
        tienda.AsignarId(_siguienteId++);
        _tiendas.Add(tienda);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Ya existe una tienda con el mismo nombre en la organización.");
        }

        return Task.CompletedTask;
    }
}
