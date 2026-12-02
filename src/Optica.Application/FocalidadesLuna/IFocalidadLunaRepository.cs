using Optica.Domain.Entities;

namespace Optica.Application.FocalidadesLuna;

public interface IFocalidadLunaRepository
{
    Task<IReadOnlyList<FocalidadLuna>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<FocalidadLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(FocalidadLuna focalidad, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
