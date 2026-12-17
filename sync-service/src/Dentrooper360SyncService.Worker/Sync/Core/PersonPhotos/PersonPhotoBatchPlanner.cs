namespace Dentrooper360SyncService.Worker.Sync.Core.PersonPhotos;

public readonly record struct PersonPhotoCandidate(string PersonId, byte[] Photo);

public sealed class PersonPhotoBatchPlan
{
    public List<PersonPhotoUpload> ToSend { get; } = [];

    public List<string> UnresolvedPersonIds { get; } = [];

    /// <summary>
    /// Last person id consumed by this plan. The next read starts after it.
    /// Null when every candidate was held back for a later batch.
    /// </summary>
    public string? AdvanceToPersonId { get; set; }

    public bool HasWork => ToSend.Count > 0 || UnresolvedPersonIds.Count > 0;
}

public readonly record struct PersonPhotoUpload(string PersonId, string Base64Photo);

/// <summary>
/// Splits one SQL page into a payload that stays under the encoded byte cap.
/// Base64 uses 4 characters for every 3 raw bytes, so the raw cap is three quarters of that budget.
/// An image that cannot fit in one batch is unresolved and does not block the cursor.
/// </summary>
public static class PersonPhotoBatchPlanner
{
    public const int MaxPhotosPerRead = 10;

    /// <summary>Encoded payload cap. Matches the Mobile API limit and stays under the 8 MB HTTP budget.</summary>
    public const int MaxBatchBytes = 4 * 1024 * 1024;

    /// <summary>Largest raw image whose Base64 form fits in <see cref="MaxBatchBytes"/>.</summary>
    public const int MaxSinglePhotoBytes = MaxBatchBytes / 4 * 3;

    public static PersonPhotoBatchPlan Plan(IReadOnlyList<PersonPhotoCandidate> photos)
    {
        var plan = new PersonPhotoBatchPlan();
        int bytes = 0;

        foreach (PersonPhotoCandidate photo in photos)
        {
            if (photo.Photo.Length > MaxSinglePhotoBytes)
            {
                plan.UnresolvedPersonIds.Add(photo.PersonId);
                plan.AdvanceToPersonId = photo.PersonId;
                continue;
            }

            string encoded = Convert.ToBase64String(photo.Photo);
            int encodedBytes = System.Text.Encoding.UTF8.GetByteCount(encoded);
            if (encodedBytes > MaxBatchBytes)
            {
                plan.UnresolvedPersonIds.Add(photo.PersonId);
                plan.AdvanceToPersonId = photo.PersonId;
                continue;
            }

            if (plan.ToSend.Count > 0 && bytes + encodedBytes > MaxBatchBytes)
                break;

            plan.ToSend.Add(new PersonPhotoUpload(photo.PersonId, encoded));
            plan.AdvanceToPersonId = photo.PersonId;
            bytes += encodedBytes;
        }

        return plan;
    }
}
