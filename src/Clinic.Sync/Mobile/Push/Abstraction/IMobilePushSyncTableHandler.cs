using Clinic.Domain.Enums;
using Clinic.Sync.Mobile.Push.Context;

namespace Clinic.Sync.Mobile.Push.Abstraction;

public interface IMobilePushSyncTableHandler
{
    string TableName { get; }

    Task ProcessAsync(MobilePushSyncContext context, CancellationToken cancellationToken);
}

public interface IMobilePushSyncTableRepository<TRecord>
{
    Task ApplyAsync(
        MobilePushSyncContext context,
        IReadOnlyList<MobilePushTableChange<TRecord>> changes,
        CancellationToken cancellationToken);
}

public readonly record struct MobilePushTableChange<TRecord>(
    SyncEntityOperation Operation,
    TRecord? Record,
    string? DeletedId);
