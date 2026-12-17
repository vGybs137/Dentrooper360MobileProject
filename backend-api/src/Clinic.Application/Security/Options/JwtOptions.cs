namespace Clinic.Application.Security.Options;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public required string Secret { get; init; }

    public required string Issuer { get; init; }

    public required string Audience { get; init; }

    public int AccessTokenLifetimeMinutes { get; init; } = 10;

    public int CoreAccessTokenLifetimeHours { get; init; } = 6;

    public int RefreshTokenLifetimeDays { get; init; } = 7;
}
