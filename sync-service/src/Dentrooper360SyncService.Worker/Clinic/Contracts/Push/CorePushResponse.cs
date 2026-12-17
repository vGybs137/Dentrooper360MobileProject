using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Push;

public sealed class CorePushResponse
{
    public Guid CustomerId { get; init; }

    public Guid BatchId { get; init; }

    public DateTimeOffset SyncTimestamp { get; init; }

    public int CreatedCount { get; init; }

    public int UpdatedCount { get; init; }

    public int DeletedCount { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }

    public IReadOnlyList<ClinicApiError>? Warnings { get; init; }
}
