using Optica.Domain.Entities;

namespace Optica.Application.TiposUso;

public interface ITipoUsoRepository
{
    Task<IReadOnlyList<TipoUso>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<TipoUso?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(TipoUso tipoUso, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
