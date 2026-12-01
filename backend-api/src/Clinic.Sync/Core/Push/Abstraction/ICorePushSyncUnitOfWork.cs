namespace Clinic.Sync.Core.Push.Abstraction;

public interface ICorePushSyncUnitOfWork
{
    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default,
        bool retryOnFailure = true);
}
