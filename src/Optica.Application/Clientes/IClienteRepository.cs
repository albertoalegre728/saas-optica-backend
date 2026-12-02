using Optica.Domain.Entities;
using Optica.Domain.Enums;

namespace Optica.Application.Clientes;

public interface IClienteRepository
{
    Task<IReadOnlyList<Cliente>> ListarAsync(int organizacionId, bool? activo, CancellationToken ct = default);

    Task<Cliente?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default);

    Task<Cliente?> ObtenerPorIdGlobalAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteDocumentoAsync(
        int organizacionId, TipoDocumento tipoDocumento, string numeroDocumento,
        int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(Cliente cliente, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
