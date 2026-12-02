using Optica.Domain.Entities;

namespace Optica.Application.ProfesionalesSalud;

public interface IProfesionalSaludRepository
{
    Task<IReadOnlyList<ProfesionalSalud>> ListarAsync(
        int organizacionId, bool incluirInactivos, CancellationToken ct = default);

    Task<ProfesionalSalud?> ObtenerPorIdAsync(int organizacionId, int id, CancellationToken ct = default);

    Task<bool> ExisteTrabajadorAsync(int organizacionId, int trabajadorId, CancellationToken ct = default);

    Task AgregarAsync(ProfesionalSalud profesional, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
