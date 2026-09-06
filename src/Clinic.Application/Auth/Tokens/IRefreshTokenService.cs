namespace Clinic.Application.Auth.Tokens;

public interface IRefreshTokenService
{
    Task<IssuedRefreshToken> IssueAsync(
        string providerId,
        Guid customerId,
        DateTimeOffset issuedAt,
        CancellationToken cancellationToken);

    Task<IssuedRefreshToken?> ValidateAndRotateAsync(
        string rawToken,
        DateTimeOffset now,
        CancellationToken cancellationToken);

    Task RevokeAsync(string rawToken, DateTimeOffset revokedAt, CancellationToken cancellationToken);
}
