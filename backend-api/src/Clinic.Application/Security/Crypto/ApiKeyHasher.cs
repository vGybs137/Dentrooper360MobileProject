using Clinic.Application.Security.Tokens;
using Clinic.Application.Validation;

namespace Clinic.Application.Security.Crypto;

public static class ApiKeyHasher
{
    public static string Hash(string apiKey)
    {
        if (!TryHash(apiKey, out string hash))
            throw new ArgumentException("API key must be a valid non-empty GUID.", nameof(apiKey));

        return hash;
    }

    public static bool TryHash(string? apiKey, out string hash)
    {
        hash = string.Empty;
        if (!GuidValidator.BeValidNonEmptyGuid(apiKey))
            return false;

        Guid key = Guid.Parse(apiKey!);
        hash = RefreshTokenGenerator.HashToken(key.ToString("D").ToLowerInvariant());
        return true;
    }
}
