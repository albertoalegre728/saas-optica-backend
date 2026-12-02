using Optica.Domain.Entities;
using Optica.Domain.Enums;

namespace Optica.Application.Trabajadores;

public interface ITrabajadorRepository
{
    Task<IReadOnlyList<Trabajador>> ListarAsync(int organizacionId, bool? activo, CancellationToken ct = default);

    Task<Trabajador?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default);

    Task<Trabajador?> ObtenerPorIdGlobalAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteDocumentoAsync(
        int organizacionId, TipoDocumentoTrabajador tipoDocumento, string numeroDocumento,
        int? excluirId = null, CancellationToken ct = default);

    Task<bool> ExisteUsuarioAsociadoAsync(
        int organizacionId, int usuarioId, int? excluirTrabajadorId = null, CancellationToken ct = default);

    Task AgregarAsync(Trabajador trabajador, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
