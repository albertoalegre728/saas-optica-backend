using Optica.Domain.Entities;

namespace Optica.Application.MarcasMontura;

public interface IMarcaMonturaRepository
{
    Task<IReadOnlyList<MarcaMontura>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<MarcaMontura?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(MarcaMontura marca, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
