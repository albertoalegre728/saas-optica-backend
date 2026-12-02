using Optica.Application.Common.Exceptions;
using Optica.Application.Trabajadores;
using Optica.Domain.Entities;
using Optica.Domain.Enums;

namespace Optica.Application.Tests;

internal sealed class TrabajadorRepositorioFake : ITrabajadorRepository
{
    private readonly List<Trabajador> _trabajadores = new();
    private int _siguienteId = 1;

    public IReadOnlyList<Trabajador> Todos => _trabajadores;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(Trabajador trabajador)
    {
        if (trabajador.Id == 0)
        {
            trabajador.AsignarId(_siguienteId++);
        }

        _trabajadores.Add(trabajador);
    }

    public Task<IReadOnlyList<Trabajador>> ListarAsync(int organizacionId, bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<Trabajador> resultado = _trabajadores
            .Where(t => t.OrganizacionId == organizacionId)
            .Where(t => activo is null || t.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<Trabajador?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(
            _trabajadores.FirstOrDefault(t => t.Id == id && t.OrganizacionId == organizacionId));
    }

    public Task<Trabajador?> ObtenerPorIdGlobalAsync(
        int id, CancellationToken ct = default)
    {
        return Task.FromResult(_trabajadores.FirstOrDefault(t => t.Id == id));
    }

    public Task<bool> ExisteDocumentoAsync(
        int organizacionId, TipoDocumentoTrabajador tipoDocumento, string numeroDocumento,
        int? excluirId = null, CancellationToken ct = default)
    {
        var existe = _trabajadores.Any(t =>
            t.OrganizacionId == organizacionId &&
            t.TipoDocumento == tipoDocumento &&
            t.NumeroDocumento == numeroDocumento &&
            (excluirId is null || t.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task<bool> ExisteUsuarioAsociadoAsync(
        int organizacionId, int usuarioId, int? excluirTrabajadorId = null, CancellationToken ct = default)
    {
        var existe = _trabajadores.Any(t =>
            t.OrganizacionId == organizacionId &&
            t.UsuarioId == usuarioId &&
            (excluirTrabajadorId is null || t.Id != excluirTrabajadorId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(Trabajador trabajador, CancellationToken ct = default)
    {
        trabajador.AsignarId(_siguienteId++);
        _trabajadores.Add(trabajador);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Conflicto de unicidad.");
        }

        return Task.CompletedTask;
    }
}
