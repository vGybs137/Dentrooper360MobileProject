using Clinic.Contracts.Sync.Common;
using Clinic.Contracts.Common;

namespace Clinic.Contracts.Sync.Core.Pull;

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
