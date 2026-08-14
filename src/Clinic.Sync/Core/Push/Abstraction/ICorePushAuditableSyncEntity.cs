namespace Clinic.Sync.Core.Push.Abstraction;

public interface ICorePushAuditableSyncEntity
{
    DateTimeOffset? CreatedAt { get; set; }

    DateTimeOffset? UpdatedAt { get; set; }

    DateTimeOffset? DeletedAt { get; set; }
}
