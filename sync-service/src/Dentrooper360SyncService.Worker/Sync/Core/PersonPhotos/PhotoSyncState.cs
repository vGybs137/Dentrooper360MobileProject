using System.Text.Json.Serialization;

namespace Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;

public enum PhotoSyncStatus
{
    Pending = 0,
    InProgress = 1,
    Completed = 2,
    Incomplete = 3,
    Failed = 4,
}

public sealed class PhotoSyncState
{
    [JsonPropertyName("status")]
    public PhotoSyncStatus Status { get; set; } = PhotoSyncStatus.Pending;

    [JsonPropertyName("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    [JsonPropertyName("last_person_id")]
    public string? LastPersonId { get; set; }

    [JsonPropertyName("unresolved_person_ids")]
    public List<string> UnresolvedPersonIds { get; set; } = [];

    [JsonPropertyName("unresolved_photos")]
    public List<UnresolvedPhoto> UnresolvedPhotos { get; set; } = [];

    [JsonPropertyName("last_error")]
    public string? LastError { get; set; }

    /// <summary>
    /// Older state files stored only person ids. Copy those into <see cref="UnresolvedPhotos"/> once.
    /// </summary>
    public void RestoreLegacyUnresolved()
    {
        if (UnresolvedPhotos.Count == 0 && UnresolvedPersonIds.Count > 0)
        {
            UnresolvedPhotos = UnresolvedPersonIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => new UnresolvedPhoto
                {
                    PersonId = id,
                    Reason = "Photo could not be sent.",
                })
                .ToList();
        }

        MirrorUnresolvedIds();
    }

    public void RecordUnresolved(string personId, string reason, DateTimeOffset attemptedAt, TimeSpan cooldown)
    {
        var existing = UnresolvedPhotos.FirstOrDefault(photo =>
            string.Equals(photo.PersonId, personId, StringComparison.Ordinal));
        if (existing is null)
        {
            existing = new UnresolvedPhoto { PersonId = personId };
            UnresolvedPhotos.Add(existing);
        }

        existing.Reason = reason;
        existing.LastAttemptAt = attemptedAt;
        existing.NextRetryAt = attemptedAt.Add(cooldown);
        MirrorUnresolvedIds();
    }

    public void Resolve(string personId)
    {
        UnresolvedPhotos.RemoveAll(photo => string.Equals(photo.PersonId, personId, StringComparison.Ordinal));
        MirrorUnresolvedIds();
    }

    private void MirrorUnresolvedIds()
    {
        UnresolvedPersonIds = UnresolvedPhotos
            .Select(photo => photo.PersonId)
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }
}

public sealed class UnresolvedPhoto
{
    [JsonPropertyName("person_id")]
    public string PersonId { get; set; } = "";

    [JsonPropertyName("reason")]
    public string Reason { get; set; } = "";

    [JsonPropertyName("last_attempt_at")]
    public DateTimeOffset? LastAttemptAt { get; set; }

    [JsonPropertyName("next_retry_at")]
    public DateTimeOffset? NextRetryAt { get; set; }

    /// <summary>
    /// A photo saved before retry timestamps existed is due immediately.
    /// </summary>
    public bool IsRetryDue(DateTimeOffset now) =>
        NextRetryAt is null || NextRetryAt <= now;
}
