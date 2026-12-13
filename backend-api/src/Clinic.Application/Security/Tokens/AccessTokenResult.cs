namespace Clinic.Application.Security.Tokens;

public sealed class AccessTokenResult
{
    public required string Token { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}
