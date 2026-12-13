namespace Clinic.Contracts.Sync.Core.Push;

public interface ICorePushSyncTablePayload
{
    string? CoreId { get; init; }

    DateTimeOffset? CreatedAt { get; init; }

    DateTimeOffset? UpdatedAt { get; init; }

    DateTimeOffset? DeletedAt { get; init; }
}
