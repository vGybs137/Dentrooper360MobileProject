using Clinic.Sync.Common.Records;

namespace Clinic.Sync.Mobile.Pull.Records;

public sealed class MobilePullResponsePayload
{
    public long Timestamp { get; set; }

    public Dictionary<string, SyncTableChanges> Changes { get; set; } = [];
}
