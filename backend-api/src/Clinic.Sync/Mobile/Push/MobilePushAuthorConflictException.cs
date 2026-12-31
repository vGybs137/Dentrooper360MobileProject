namespace Clinic.Sync.Mobile.Push;

public sealed class MobilePushAuthorConflictException(string entityType, string entityId)
    : Exception($"A pending or processing mutation for {entityType} '{entityId}' does not belong to the authenticated operator.")
{
    public string EntityType { get; } = entityType;

    public string EntityId { get; } = entityId;
}
