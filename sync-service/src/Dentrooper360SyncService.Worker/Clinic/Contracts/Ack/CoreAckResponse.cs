using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;

public sealed class CoreAckResponse
{
    public Guid CustomerId { get; init; }

    public Guid BatchId { get; init; }

    public DateTimeOffset SyncTimestamp { get; init; }

    public int AckedCount { get; init; }

    public int CreatedCount { get; init; }

    public int ErrorCount { get; init; }

    public int ConflictCount { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }

    public IReadOnlyList<ClinicApiError>? Warnings { get; init; }
}
