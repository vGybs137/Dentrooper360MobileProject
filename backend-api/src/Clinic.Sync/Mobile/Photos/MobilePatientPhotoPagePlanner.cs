namespace Clinic.Sync.Mobile.Photos;

public readonly record struct MobilePatientPhotoCandidate(
    Guid PatientId,
    DateTimeOffset UpdatedAt,
    int RawLength);

public sealed class MobilePatientPhotoPagePlan
{
    public List<MobilePatientPhotoCandidate> Included { get; } = [];

    public MobilePatientPhotoCandidate? Cursor { get; set; }

    /// <summary>
    /// True when a later candidate was left for the next request.
    /// </summary>
    public bool StoppedEarly { get; set; }
}

/// <summary>
/// Chooses which photo rows fit in one phone response.
/// A single image larger than the budget is skipped so the cursor can move past it.
/// </summary>
public static class MobilePatientPhotoPagePlanner
{
    public const int MaxPhotos = 10;

    public const int MaxEncodedCharacters = 512 * 1024;

    public const int MaxScan = 50;

    public static int EncodedLength(int rawLength)
    {
        if (rawLength <= 0)
            return 0;

        return (rawLength + 2) / 3 * 4;
    }

    public static MobilePatientPhotoPagePlan Plan(
        IReadOnlyList<MobilePatientPhotoCandidate> candidates,
        int maxPhotos = MaxPhotos)
    {
        int photoCap = Math.Clamp(maxPhotos, 1, MaxPhotos);
        var plan = new MobilePatientPhotoPagePlan();
        int photos = 0;
        int encoded = 0;

        foreach (MobilePatientPhotoCandidate candidate in candidates)
        {
            int size = EncodedLength(candidate.RawLength);
            bool isPhoto = candidate.RawLength > 0;

            if (size > MaxEncodedCharacters)
            {
                plan.Cursor = candidate;
                continue;
            }

            if (isPhoto && photos >= photoCap)
            {
                plan.StoppedEarly = true;
                return plan;
            }

            if (plan.Included.Count > 0 && encoded + size > MaxEncodedCharacters)
            {
                plan.StoppedEarly = true;
                return plan;
            }

            plan.Included.Add(candidate);
            plan.Cursor = candidate;
            encoded += size;
            if (isPhoto)
                photos++;
        }

        return plan;
    }
}
