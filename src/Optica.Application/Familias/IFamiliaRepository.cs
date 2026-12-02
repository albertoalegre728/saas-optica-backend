using Optica.Domain.Entities;

namespace Optica.Application.Familias;

public interface IFamiliaRepository
{
    Task<IReadOnlyList<Familia>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<Familia?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(Familia familia, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
