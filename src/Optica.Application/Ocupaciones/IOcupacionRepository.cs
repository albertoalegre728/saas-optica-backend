using Optica.Domain.Entities;

namespace Optica.Application.Ocupaciones;

public interface IOcupacionRepository
{
    Task<IReadOnlyList<Ocupacion>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<Ocupacion?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(Ocupacion ocupacion, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
