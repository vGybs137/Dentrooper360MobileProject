namespace Clinic.Domain;

public interface IAuditableEntity
{
    DateTimeOffset CreatedAt { get; set; }

    DateTimeOffset? UpdatedAt { get; set; }

    string? UpdatedByProviderId { get; set; }

    DateTimeOffset? DeletedAt { get; set; }

    string? DeletedByProviderId { get; set; }

    DateTimeOffset LastSyncedAt { get; set; }

    DateTimeOffset LastModifiedAt { get; set; }
}
