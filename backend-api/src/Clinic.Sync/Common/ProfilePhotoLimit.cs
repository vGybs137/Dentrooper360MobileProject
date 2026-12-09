namespace Clinic.Sync.Common;

/// <summary>
/// One encoded-size cap for person push, patient push, and the photo batch.
/// The check uses the encoded length so an oversized image is rejected before it is decoded.
/// </summary>
public static class ProfilePhotoLimit
{
    public const int MaxEncodedCharacters = 4 * 1024 * 1024;

    public const int MaxDecodedBytes = MaxEncodedCharacters / 4 * 3;

    public static bool ExceedsEncodedLimit(string? encoded) =>
        !string.IsNullOrWhiteSpace(encoded) && encoded.Trim().Length > MaxEncodedCharacters;
}
