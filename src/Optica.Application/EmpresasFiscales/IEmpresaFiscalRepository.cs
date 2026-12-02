using Optica.Domain.Entities;

namespace Optica.Application.EmpresasFiscales;

public interface IEmpresaFiscalRepository
{
    Task<EmpresaFiscal?> ObtenerPorOrganizacionAsync(int organizacionId, CancellationToken ct = default);

    Task<bool> ExisteRucAsync(string ruc, int? excluirId = null, CancellationToken ct = default);

    Task AgregarAsync(EmpresaFiscal empresa, CancellationToken ct = default);

    Task GuardarCambiosAsync(CancellationToken ct = default);
}
