using Clinic.Infrastructure.Persistence;
using Clinic.Sync.Core.Push.Abstraction;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncUnitOfWork(ClinicDbContext db) : ICorePushSyncUnitOfWork
{
    private readonly ClinicDbContext _db = db;

    public Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default,
        bool retryOnFailure = true)
    {
        ArgumentNullException.ThrowIfNull(action);

        IExecutionStrategy strategy = retryOnFailure
            || _db.Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) != true
            ? _db.Database.CreateExecutionStrategy()
            : new SqlServerRetryingExecutionStrategy(_db, 0, TimeSpan.Zero, errorNumbersToAdd: null);

        return strategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _db.Database.BeginTransactionAsync(cancellationToken);

            try
            {
                await action(cancellationToken);
                await _db.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            }
            catch
            {
                await transaction.RollbackAsync(cancellationToken);
                throw;
            }
        });
    }
}
