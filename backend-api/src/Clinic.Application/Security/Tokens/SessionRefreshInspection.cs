namespace Clinic.Application.Security.Tokens;

public sealed class SessionRefreshInspection
{
    public required SessionRefreshStatus Status { get; init; }

    public SessionRefreshIdentity? Identity { get; init; }

    public string? AccessToken { get; init; }

    public DateTimeOffset? AccessExpiresAt { get; init; }

    public string? RefreshToken { get; init; }

    public DateTimeOffset? RefreshExpiresAt { get; init; }
}
