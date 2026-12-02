using Optica.Application.Clientes;
using Optica.Domain.Entities;
using Optica.Domain.Enums;

namespace Optica.Application.Tests;

internal sealed class ClienteRepositorioFake : IClienteRepository
{
    private readonly List<Cliente> _clientes = new();
    private int _siguienteId = 1;

    public IReadOnlyList<Cliente> Todos => _clientes;

    public void Sembrar(Cliente cliente)
    {
        if (cliente.Id == 0)
        {
            cliente.AsignarId(_siguienteId++);
        }

        _clientes.Add(cliente);
    }

    public Task<IReadOnlyList<Cliente>> ListarAsync(int organizacionId, bool? activo, CancellationToken ct = default)
    {
        IReadOnlyList<Cliente> resultado = _clientes
            .Where(c => c.OrganizacionId == organizacionId)
            .Where(c => activo is null || c.Activo == activo)
            .ToList();

        return Task.FromResult(resultado);
    }

    public Task<Cliente?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default)
    {
        return Task.FromResult(
            _clientes.FirstOrDefault(c => c.Id == id && c.OrganizacionId == organizacionId));
    }

    public Task<Cliente?> ObtenerPorIdGlobalAsync(
        int id, CancellationToken ct = default)
    {
        return Task.FromResult(_clientes.FirstOrDefault(c => c.Id == id));
    }

    public Task<bool> ExisteDocumentoAsync(
        int organizacionId, TipoDocumento tipoDocumento, string numeroDocumento,
        int? excluirId = null, CancellationToken ct = default)
    {
        var existe = _clientes.Any(c =>
            c.OrganizacionId == organizacionId &&
            c.TipoDocumento == tipoDocumento &&
            c.NumeroDocumento == numeroDocumento &&
            (excluirId is null || c.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(Cliente cliente, CancellationToken ct = default)
    {
        cliente.AsignarId(_siguienteId++);
        _clientes.Add(cliente);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        return Task.CompletedTask;
    }
}
