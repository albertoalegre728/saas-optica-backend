using Optica.Application.Common.Exceptions;
using Optica.Application.EmpresasFiscales;
using Optica.Domain.Entities;

namespace Optica.Application.Tests;

internal sealed class EmpresaFiscalRepositorioFake : IEmpresaFiscalRepository
{
    private readonly List<EmpresaFiscal> _empresas = new();
    private int _siguienteId = 1;

    public IReadOnlyList<EmpresaFiscal> Todos => _empresas;

    public bool SimularConflictoDeUnicidadAlGuardar { get; set; }

    public void Sembrar(EmpresaFiscal empresa)
    {
        if (empresa.Id == 0)
        {
            empresa.AsignarId(_siguienteId++);
        }

        _empresas.Add(empresa);
    }

    public Task<EmpresaFiscal?> ObtenerPorOrganizacionAsync(int organizacionId, CancellationToken ct = default)
    {
        return Task.FromResult(_empresas.FirstOrDefault(e => e.OrganizacionId == organizacionId));
    }

    public Task<bool> ExisteRucAsync(string ruc, int? excluirId = null, CancellationToken ct = default)
    {
        var normalizado = ruc.Trim();
        var existe = _empresas.Any(e => e.Ruc == normalizado && (excluirId is null || e.Id != excluirId));

        return Task.FromResult(existe);
    }

    public Task AgregarAsync(EmpresaFiscal empresa, CancellationToken ct = default)
    {
        empresa.AsignarId(_siguienteId++);
        _empresas.Add(empresa);
        return Task.CompletedTask;
    }

    public Task GuardarCambiosAsync(CancellationToken ct = default)
    {
        if (SimularConflictoDeUnicidadAlGuardar)
        {
            throw new ConflictoException("Conflicto de unicidad.");
        }

        return Task.CompletedTask;
    }
}
