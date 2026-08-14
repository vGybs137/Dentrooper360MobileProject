using Clinic.Contracts.Common;

namespace Clinic.Sync.Core.Ack.Records;

public sealed class CoreAckResponsePayload
{
    public Guid CustomerId { get; set; }

    public Guid BatchId { get; set; }

    public DateTimeOffset SyncTimestamp { get; set; }

    public int AckedCount { get; set; }

    public int CreatedCount { get; set; }

    public int ErrorCount { get; set; }

    public int ConflictCount { get; set; }

    public IReadOnlyList<ResponseError> Errors { get; set; } = [];

    public IReadOnlyList<ResponseError> Warnings { get; set; } = [];
}
