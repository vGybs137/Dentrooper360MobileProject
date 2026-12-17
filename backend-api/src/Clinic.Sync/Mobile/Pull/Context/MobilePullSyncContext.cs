using Clinic.Contracts.Sync.Common;
using Clinic.Sync.Common.Records;
using Clinic.Domain.Enums;

namespace Clinic.Sync.Mobile.Pull.Context;

public sealed class MobilePullSyncContext
{
    public Guid CustomerId { get; set; }

    public DateTimeOffset LastPulledSince { get; set; }

    public DateTimeOffset SnapshotTimestamp { get; set; }

    public int? SchemaVersion { get; set; }

    public MobilePullMigrationState Migration { get; set; } = MobilePullMigrationState.Empty;

    public MobileSyncScope SyncScope { get; set; } = MobileSyncScope.FullClinic;

    public int ScopeVersion { get; set; } = 1;

    /// <summary>
    /// Authenticated provider id (JWT sub). Required for ProviderPanel filtering.
    /// </summary>
    public string? ProviderId { get; set; }

    public Dictionary<string, SyncTableChanges> Changes { get; set; } = [];

    /// <summary>
    /// When set, patient rows are returned one page at a time. Null keeps the full result for older clients.
    /// </summary>
    public int? PageSize { get; set; }

    public Guid? PatientAfterId { get; set; }

    public bool IncludeProfilePhotos { get; set; } = true;

    public bool HasMore { get; set; }

    public Guid? NextPatientId { get; set; }
}
