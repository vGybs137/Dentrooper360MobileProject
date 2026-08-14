using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Tests.Infrastructure;

public sealed class ImmediateCorePushSyncUnitOfWork : ICorePushSyncUnitOfWork
{
    public Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        return action(cancellationToken);
    }
}
