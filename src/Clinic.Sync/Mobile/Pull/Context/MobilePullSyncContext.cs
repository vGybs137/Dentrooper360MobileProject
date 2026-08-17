using Clinic.Sync.Common.Records;

namespace Clinic.Sync.Mobile.Pull.Context;

public sealed class MobilePullSyncContext
{
    public Guid CustomerId { get; set; }

    public DateTimeOffset LastPulledSince { get; set; }

    public DateTimeOffset SnapshotTimestamp { get; set; }

    public int? SchemaVersion { get; set; }

    public MobilePullMigrationState Migration { get; set; } = MobilePullMigrationState.Empty;

    public Dictionary<string, SyncTableChanges> Changes { get; set; } = [];
}
