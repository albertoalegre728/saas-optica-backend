using Optica.Domain.Entities;

namespace Optica.Application.Laboratorios;

public interface ILaboratorioRepository
{
    Task<IReadOnlyList<Laboratorio>> ListarAsync(bool? activo, CancellationToken ct = default);

    Task<Laboratorio?> ObtenerPorIdAsync(int id, CancellationToken ct = default);

    Task<bool> ExisteProveedorAsync(int proveedorId, CancellationToken ct = default);

    Task AgregarAsync(Laboratorio laboratorio, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
