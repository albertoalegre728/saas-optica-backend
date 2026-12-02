using Optica.Application.Common;

namespace Optica.Application.Tests;

internal sealed class UnitOfWorkFake : IUnitOfWork
{
    public bool CommitLlamado { get; private set; }
    public bool RollbackLlamado { get; private set; }
    public Action? AlFallar { get; set; }

    public async Task EjecutarEnTransaccionAsync(
        Func<CancellationToken, Task> operacion, CancellationToken ct = default)
    {
        try
        {
            await operacion(ct);
            CommitLlamado = true;
        }
        catch
        {
            RollbackLlamado = true;
            AlFallar?.Invoke();
            throw;
        }
    }
}
