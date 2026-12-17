using Clinic.Contracts.Common;

namespace Clinic.Contracts.Sync.Core.Push;

public sealed class CorePushResponsePayload
{
    public Guid CustomerId { get; set; }

    public Guid BatchId { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public int CreatedCount { get; set; }

    public int UpdatedCount { get; set; }

    public int DeletedCount { get; set; }

    public IReadOnlyList<ResponseError> Errors { get; set; } = [];

    public IReadOnlyList<ResponseError> Warnings { get; set; } = [];
}
