using Clinic.Infrastructure.Persistence;
using Clinic.Sync.Common;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Mobile.Push;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public sealed class CorePushSyncUnitOfWork(ClinicDbContext db) : ICorePushSyncUnitOfWork
{
    private readonly ClinicDbContext _db = db;

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> action,
        CancellationToken cancellationToken = default,
        bool retryOnFailure = true)
    {
        ArgumentNullException.ThrowIfNull(action);

        IExecutionStrategy strategy = retryOnFailure
            || _db.Database.ProviderName?.Contains("SqlServer", StringComparison.OrdinalIgnoreCase) != true
            ? _db.Database.CreateExecutionStrategy()
            : new SqlServerRetryingExecutionStrategy(_db, 0, TimeSpan.Zero, errorNumbersToAdd: null);

        try
        {
            await strategy.ExecuteAsync(async () =>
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
        catch (DbUpdateException exception) when (IsOpenOutboxUniquenessConflict(exception))
        {
            throw new MobilePushAuthorConflictException("outbox", "concurrent");
        }
        catch (Exception exception) when (exception is not OperationCanceledException
            and not SyncBatchRejectedException
            and not MobilePushConflictException
            and not MobilePushAuthorConflictException
            and not MobilePushOperatorIneligibleException
            and not MobilePushMissingAttributionException)
        {
            // Retries already ran against the original provider exception. Hide its message from callers.
            throw new InvalidOperationException(SyncClientError.Message, exception);
        }
    }

    private static bool IsOpenOutboxUniquenessConflict(DbUpdateException exception)
    {
        string message = exception.InnerException?.Message ?? exception.Message;
        return message.Contains("UX_mobile_sync_outbox_pending_entity", StringComparison.OrdinalIgnoreCase)
            || message.Contains("UX_mobile_sync_outbox_processing_entity", StringComparison.OrdinalIgnoreCase)
            || (message.Contains("mobile_sync_outbox", StringComparison.OrdinalIgnoreCase)
                && (message.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase)
                    || message.Contains("duplicate", StringComparison.OrdinalIgnoreCase)));
    }
}
