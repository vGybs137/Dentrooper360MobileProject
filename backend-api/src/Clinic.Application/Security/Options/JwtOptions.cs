namespace Clinic.Application.Security.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public required string Issuer { get; init; }

    public required string CoreAudience { get; init; }

    public required string DeviceAudience { get; init; }

    public required string CoreSigningKey { get; init; }

    public required string DeviceSigningKey { get; init; }

    public int CoreAccessTokenLifetimeMinutes { get; init; } = 60;

    public int CoreRefreshInactivityDays { get; init; } = 90;

    public int DeviceAccessTokenLifetimeMinutes { get; init; } = 10;

    public int DeviceRefreshInactivityDays { get; init; } = 30;

    public int ProviderSessionInactivityDays { get; init; } = 7;

    public int ProviderSessionAbsoluteLifetimeDays { get; init; } = 30;

    public int RegistrationRecoveryInactivityDays { get; init; } = 365;
}
