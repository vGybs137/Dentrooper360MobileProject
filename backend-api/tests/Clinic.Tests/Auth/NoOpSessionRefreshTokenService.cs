using Clinic.Application.Security.Tokens;

namespace Clinic.Tests.Auth;

internal sealed class NoOpSessionRefreshTokenService : ISessionRefreshTokenService
{
    public Task RegisterAsync(
        SessionRefreshIdentity identity,
        DateTimeOffset createdAt,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task<SessionRefreshInspection> InspectAsync(
        SessionRefreshIdentity presented,
        DateTimeOffset now,
        CancellationToken cancellationToken) =>
        Task.FromResult(new SessionRefreshInspection { Status = SessionRefreshStatus.Unknown });

    public Task RevokeReplacedAsync(
        Guid tokenId,
        Guid replacedByTokenId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task RevokeFamilyAsync(
        Guid sessionId,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;

    public Task RevokePresentedAsync(
        SessionRefreshIdentity presented,
        DateTimeOffset revokedAt,
        CancellationToken cancellationToken) =>
        Task.CompletedTask;
}
