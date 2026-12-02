using Optica.Domain.Entities;

namespace Optica.Application.TratamientosLuna;

public interface ITratamientoLunaRepository
{
    Task<IReadOnlyList<TratamientoLuna>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<TratamientoLuna?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteNombreAsync(string nombre, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(TratamientoLuna tratamiento, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
