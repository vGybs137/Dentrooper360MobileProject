using Clinic.Domain.Enums;
using Clinic.Sync.Mobile.Pull.Context;

namespace Clinic.Sync.Mobile.Pull.Abstraction;

public interface IMobilePullSyncTableHandler
{
    string TableName { get; }

    Task ProcessAsync(MobilePullSyncContext context, CancellationToken cancellationToken);
}

public interface IMobilePullSyncTableRepository<TRecord>
{
    Task<IReadOnlyList<MobilePullTableChange<TRecord>>> LoadAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MobilePullTableChange<TRecord>>> LoadAllAsync(
        MobilePullSyncContext context,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<MobilePullTableChange<TRecord>>> LoadForMigrationColumnsAsync(
        MobilePullSyncContext context,
        IReadOnlyList<string> columns,
        CancellationToken cancellationToken);
}

public readonly record struct MobilePullTableChange<TRecord>(
    SyncEntityOperation Operation,
    TRecord? Record,
    string? DeletedId);
