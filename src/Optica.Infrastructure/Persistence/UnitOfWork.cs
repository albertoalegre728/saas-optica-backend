using Optica.Application.Common;

namespace Optica.Infrastructure.Persistence;

public class UnitOfWork : IUnitOfWork
{
    private readonly AppDbContext _contexto;

    public UnitOfWork(AppDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task EjecutarEnTransaccionAsync(
        Func<CancellationToken, Task> operacion, CancellationToken ct = default)
    {
        await using var transaccion = await _contexto.Database.BeginTransactionAsync(ct);

        try
        {
            await operacion(ct);
            await transaccion.CommitAsync(ct);
        }
        catch
        {
            await transaccion.RollbackAsync(ct);
            throw;
        }
    }
}
