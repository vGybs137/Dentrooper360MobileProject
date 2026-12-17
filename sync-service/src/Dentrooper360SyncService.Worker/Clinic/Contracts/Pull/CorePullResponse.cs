using Dentrooper360SyncService.Worker.Clinic.Contracts.Common;

namespace Dentrooper360SyncService.Worker.Clinic.Contracts.Pull;

public sealed class CorePullResponse
{
    public Guid CustomerId { get; init; }

    public Guid BatchId { get; init; }

    public DateTimeOffset SyncTimestamp { get; init; }

    public Dictionary<string, SyncTableChanges> Changes { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    public int CreatedCount { get; init; }

    public int UpdatedCount { get; init; }

    public int DeletedCount { get; init; }

    public IReadOnlyList<ClinicApiError>? Errors { get; init; }
}
