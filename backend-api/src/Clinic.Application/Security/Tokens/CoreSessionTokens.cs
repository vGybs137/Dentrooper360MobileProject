namespace Clinic.Application.Security.Tokens;

public sealed class CoreSessionTokens
{
    public required string AccessToken { get; init; }

    public required string RefreshToken { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }

    public required DateTimeOffset RefreshExpiresAt { get; init; }

    public required string CustomerId { get; init; }

    public required string ProductId { get; init; }

    public string? InstallationId { get; init; }

    public required Guid SessionId { get; init; }
}
