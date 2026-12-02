using Optica.Domain.Entities;

namespace Optica.Application.IndicesRefraccion;

public interface IIndiceRefraccionRepository
{
    Task<IReadOnlyList<IndiceRefraccion>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<IndiceRefraccion?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(IndiceRefraccion indice, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
