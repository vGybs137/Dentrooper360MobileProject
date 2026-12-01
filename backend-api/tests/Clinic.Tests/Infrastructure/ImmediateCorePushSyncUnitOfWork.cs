using Clinic.Infrastructure.Persistence;
using Clinic.Sync.Core.Push.Abstraction;

namespace Clinic.Tests.Infrastructure;

public sealed class ImmediateCorePushSyncUnitOfWork(ClinicDbContext db) : ICorePushSyncUnitOfWork
{
    private readonly ClinicDbContext _db = db;

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default,
        bool retryOnFailure = true)
    {
        ArgumentNullException.ThrowIfNull(action);

        await action(cancellationToken);
        await _db.SaveChangesAsync(cancellationToken);
    }
}
