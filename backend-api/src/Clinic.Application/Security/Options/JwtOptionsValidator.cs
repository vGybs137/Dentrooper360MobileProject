using System.Text;
using Clinic.Application.Security.Crypto;
using Microsoft.Extensions.Options;

namespace Clinic.Application.Security.Options;

public sealed class JwtOptionsValidator(bool rejectDevelopmentPlaceholders = false) : IValidateOptions<JwtOptions>
{
    public const int MinimumSigningKeyBytes = 32;

    private static readonly string[] PlaceholderMarkers =
    [
        "dev-only-",
        "change-in-production",
        "changeme",
        "replace-me",
        "placeholder"
    ];

    public static bool ContainsDevelopmentPlaceholder(string? key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return false;

        foreach (string marker in PlaceholderMarkers)
        {
            if (key.Contains(marker, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public ValidateOptionsResult Validate(string? name, JwtOptions options)
    {
        List<string> failures = [];

        if (string.IsNullOrWhiteSpace(options.Issuer))
            failures.Add("Jwt:Issuer is required.");

        if (string.IsNullOrWhiteSpace(options.CoreAudience))
            failures.Add("Jwt:CoreAudience is required.");

        if (string.IsNullOrWhiteSpace(options.DeviceAudience))
            failures.Add("Jwt:DeviceAudience is required.");

        if (!string.IsNullOrWhiteSpace(options.CoreAudience) &&
            !string.IsNullOrWhiteSpace(options.DeviceAudience) &&
            string.Equals(options.CoreAudience.Trim(), options.DeviceAudience.Trim(), StringComparison.OrdinalIgnoreCase))
        {
            failures.Add("Jwt:CoreAudience and Jwt:DeviceAudience must be distinct.");
        }

        if (string.IsNullOrWhiteSpace(options.CoreSigningKey) ||
            Encoding.UTF8.GetByteCount(options.CoreSigningKey) < MinimumSigningKeyBytes)
        {
            failures.Add($"Jwt:CoreSigningKey must be at least {MinimumSigningKeyBytes} UTF-8 bytes (256 bits).");
        }

        if (string.IsNullOrWhiteSpace(options.DeviceSigningKey) ||
            Encoding.UTF8.GetByteCount(options.DeviceSigningKey) < MinimumSigningKeyBytes)
        {
            failures.Add($"Jwt:DeviceSigningKey must be at least {MinimumSigningKeyBytes} UTF-8 bytes (256 bits).");
        }

        if (!string.IsNullOrWhiteSpace(options.CoreSigningKey) &&
            !string.IsNullOrWhiteSpace(options.DeviceSigningKey) &&
            SharedSecretComparer.Equals(options.CoreSigningKey, options.DeviceSigningKey))
        {
            failures.Add("Jwt:CoreSigningKey and Jwt:DeviceSigningKey must be independent keys.");
        }

        if (rejectDevelopmentPlaceholders)
        {
            if (ContainsDevelopmentPlaceholder(options.CoreSigningKey))
                failures.Add("Jwt:CoreSigningKey must not use a development placeholder value.");

            if (ContainsDevelopmentPlaceholder(options.DeviceSigningKey))
                failures.Add("Jwt:DeviceSigningKey must not use a development placeholder value.");
        }

        if (options.CoreAccessTokenLifetimeMinutes is < 1 or > 1440)
            failures.Add("Jwt:CoreAccessTokenLifetimeMinutes must be between 1 and 1440.");

        if (options.CoreRefreshInactivityDays is < 1 or > 3650)
            failures.Add("Jwt:CoreRefreshInactivityDays must be between 1 and 3650.");

        if (options.DeviceAccessTokenLifetimeMinutes is < 1 or > 1440)
            failures.Add("Jwt:DeviceAccessTokenLifetimeMinutes must be between 1 and 1440.");

        if (options.DeviceRefreshInactivityDays is < 1 or > 3650)
            failures.Add("Jwt:DeviceRefreshInactivityDays must be between 1 and 3650.");

        if (options.ProviderSessionInactivityDays is < 1 or > 365)
            failures.Add("Jwt:ProviderSessionInactivityDays must be between 1 and 365.");

        if (options.ProviderSessionAbsoluteLifetimeDays is < 1 or > 3650)
            failures.Add("Jwt:ProviderSessionAbsoluteLifetimeDays must be between 1 and 3650.");

        if (options.ProviderSessionAbsoluteLifetimeDays < options.ProviderSessionInactivityDays)
        {
            failures.Add(
                "Jwt:ProviderSessionAbsoluteLifetimeDays must be greater than or equal to Jwt:ProviderSessionInactivityDays.");
        }

        if (options.RegistrationRecoveryInactivityDays is < 1 or > 3650)
            failures.Add("Jwt:RegistrationRecoveryInactivityDays must be between 1 and 3650.");

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
