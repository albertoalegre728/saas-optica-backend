namespace Optica.Application.Common;

public interface IUnitOfWork
{
    Task EjecutarEnTransaccionAsync(
        Func<CancellationToken, Task> operacion, CancellationToken ct = default);
}
