using Optica.Domain.Entities;

namespace Optica.Application.TecnologiasLuna;

public interface ITecnologiaLunaRepository
{
    Task<IReadOnlyList<TecnologiaLuna>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<TecnologiaLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(TecnologiaLuna tecnologia, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
