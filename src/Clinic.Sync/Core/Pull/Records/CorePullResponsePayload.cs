using Clinic.Contracts.Common;
using Clinic.Sync.Common.Records;

namespace Clinic.Sync.Core.Pull.Records;

public sealed class CorePullResponsePayload
{
    public Guid CustomerId { get; set; }

    public Guid BatchId { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public Dictionary<string, SyncTableChanges> Changes { get; set; } = [];

    public int CreatedCount { get; set; }

    public int UpdatedCount { get; set; }

    public int DeletedCount { get; set; }

    public IReadOnlyList<ResponseError> Errors { get; set; } = [];

    public IReadOnlyList<ResponseError> Warnings { get; set; } = [];
}
