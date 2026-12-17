using Clinic.Contracts.Sync.Common;

namespace Clinic.Contracts.Sync.Mobile.Pull;

public sealed class MobilePullResponsePayload
{
    public long Timestamp { get; set; }

    public Dictionary<string, SyncTableChanges> Changes { get; set; } = [];

    /// <summary>Applied sync scope code (e.g. full_clinic).</summary>
    public string AppliedSyncScope { get; set; } = "full_clinic";

    public int ScopeVersion { get; set; } = 1;

    public bool HasMore { get; set; }

    public Guid? NextPatientId { get; set; }
}
