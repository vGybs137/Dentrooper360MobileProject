using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Tokens;
using Clinic.Application.Security.Audit;
using Clinic.Contracts.Auth;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class SessionRefreshTokenServiceTests
{
    private static readonly DateTimeOffset IssuedAt = new(2026, 12, 8, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SessionId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");

    [Fact]
    public async Task InspectAsync_AcceptsTheRecordedToken()
    {
        FakeSessionRefreshTokenRepository repository = new();
        SessionRefreshTokenService service = CreateService(repository);
        SessionRefreshIdentity issued = Identity(Guid.NewGuid());

        await service.RegisterAsync(issued, IssuedAt, CancellationToken.None);
        SessionRefreshInspection inspection = await service.InspectAsync(
            issued,
            IssuedAt.AddMinutes(1),
            CancellationToken.None);

        Assert.Equal(SessionRefreshStatus.Active, inspection.Status);
        Assert.Equal(issued.TokenId, inspection.Active!.TokenId);
        Assert.Equal(SessionId, inspection.Active.SessionId);
    }

    [Fact]
    public async Task InspectAsync_UnknownOrMismatchedTokenDoesNotRevokeTheFamily()
    {
        FakeSessionRefreshTokenRepository repository = new();
        SessionRefreshTokenService service = CreateService(repository);
        SessionRefreshIdentity issued = Identity(Guid.NewGuid());
        await service.RegisterAsync(issued, IssuedAt, CancellationToken.None);

        SessionRefreshInspection unknown = await service.InspectAsync(
            Identity(Guid.NewGuid()),
            IssuedAt.AddMinutes(1),
            CancellationToken.None);
        SessionRefreshInspection mismatched = await service.InspectAsync(
            Identity(issued.TokenId, tokenHash: "different-hash"),
            IssuedAt.AddMinutes(1),
            CancellationToken.None);

        Assert.Equal(SessionRefreshStatus.Unknown, unknown.Status);
        Assert.Equal(SessionRefreshStatus.Unknown, mismatched.Status);
        Assert.Null(repository.Tokens[0].RevokedAt);
    }

    [Fact]
    public async Task RevokePresentedAsync_RevokesTheCurrentTokenAndItsReplacement()
    {
        FakeSessionRefreshTokenRepository repository = new();
        RecordingAuthAuditService audit = new();
        SessionRefreshTokenService service = CreateService(repository, audit);
        SessionRefreshIdentity original = Identity(Guid.NewGuid());
        SessionRefreshIdentity rotated = Identity(Guid.NewGuid());
        await service.RegisterAsync(original, IssuedAt, CancellationToken.None);
        await service.RegisterAsync(rotated, IssuedAt.AddMinutes(1), CancellationToken.None);
        await service.RevokeReplacedAsync(original.TokenId, rotated.TokenId, IssuedAt.AddMinutes(1), CancellationToken.None);

        await service.RevokePresentedAsync(original, IssuedAt.AddMinutes(2), CancellationToken.None);

        Assert.All(repository.Tokens, token => Assert.NotNull(token.RevokedAt));
        Assert.Empty(audit.Events);

        SessionRefreshInspection reuse = await service.InspectAsync(
            rotated,
            IssuedAt.AddMinutes(3),
            CancellationToken.None);
        Assert.Equal(SessionRefreshStatus.Reuse, reuse.Status);
        Assert.Contains(
            audit.Events,
            item => item.EventType == AuthAuditEventType.RefreshReuseDetected && !item.Succeeded);
    }

    [Fact]
    public async Task InspectAsync_ReuseOfRotatedTokenRevokesTheReplacement()
    {
        FakeSessionRefreshTokenRepository repository = new();
        SessionRefreshTokenService service = CreateService(repository);
        SessionRefreshIdentity original = Identity(Guid.NewGuid());
        SessionRefreshIdentity rotated = Identity(Guid.NewGuid());
        await service.RegisterAsync(original, IssuedAt, CancellationToken.None);
        await service.RegisterAsync(rotated, IssuedAt.AddMinutes(1), CancellationToken.None);
        await service.RevokeReplacedAsync(original.TokenId, rotated.TokenId, IssuedAt.AddMinutes(1), CancellationToken.None);

        SessionRefreshInspection reuse = await service.InspectAsync(
            original,
            IssuedAt.AddMinutes(2),
            CancellationToken.None);

        Assert.Equal(SessionRefreshStatus.Reuse, reuse.Status);
        Assert.All(repository.Tokens, token => Assert.NotNull(token.RevokedAt));

        SessionRefreshInspection successor = await service.InspectAsync(
            rotated,
            IssuedAt.AddMinutes(3),
            CancellationToken.None);
        Assert.Equal(SessionRefreshStatus.Reuse, successor.Status);
    }

    private static SessionRefreshTokenService CreateService(
        ISessionRefreshTokenRepository repository,
        IAuthAuditService? audit = null) =>
        new(repository, audit ?? new NoOpAuthAuditService());

    private static SessionRefreshIdentity Identity(Guid tokenId, string? tokenHash = null) =>
        new()
        {
            TokenId = tokenId,
            SessionId = SessionId,
            TokenKind = AuthTokenKinds.CoreRefresh,
            CustomerId = CustomerId,
            ProductId = "dentrooper360",
            TokenHash = tokenHash ?? tokenId.ToString("N"),
            ExpiresAt = IssuedAt.AddDays(7)
        };

    private sealed class RecordingAuthAuditService : IAuthAuditService
    {
        public List<AuthAuditEvent> Events { get; } = [];

        public Task RecordAsync(AuthAuditEvent auditEvent, CancellationToken cancellationToken)
        {
            Events.Add(auditEvent);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeSessionRefreshTokenRepository : ISessionRefreshTokenRepository
    {
        public List<SessionRefreshTokenRecord> Tokens { get; } = [];

        public Task CreateAsync(SessionRefreshTokenRecord token, CancellationToken cancellationToken)
        {
            Tokens.Add(token);
            return Task.CompletedTask;
        }

        public Task<SessionRefreshTokenRecord?> FindByIdAsync(Guid tokenId, CancellationToken cancellationToken) =>
            Task.FromResult(Tokens.FirstOrDefault(item => item.Id == tokenId));

        public Task RevokeAsync(
            Guid tokenId,
            DateTimeOffset revokedAt,
            Guid? replacedByTokenId,
            CancellationToken cancellationToken)
        {
            int index = Tokens.FindIndex(item => item.Id == tokenId && item.RevokedAt is null);
            if (index >= 0)
                Tokens[index] = Copy(Tokens[index], revokedAt, replacedByTokenId);

            return Task.CompletedTask;
        }

        public Task RevokeFamilyAsync(
            Guid sessionId,
            DateTimeOffset revokedAt,
            CancellationToken cancellationToken)
        {
            for (int index = 0; index < Tokens.Count; index++)
            {
                SessionRefreshTokenRecord existing = Tokens[index];
                if (existing.SessionId == sessionId && existing.RevokedAt is null)
                    Tokens[index] = Copy(existing, revokedAt, existing.ReplacedByTokenId);
            }

            return Task.CompletedTask;
        }

        private static SessionRefreshTokenRecord Copy(
            SessionRefreshTokenRecord existing,
            DateTimeOffset revokedAt,
            Guid? replacedByTokenId) =>
            new()
            {
                Id = existing.Id,
                TokenKind = existing.TokenKind,
                CustomerId = existing.CustomerId,
                ProductId = existing.ProductId,
                DeviceId = existing.DeviceId,
                SessionId = existing.SessionId,
                TokenHash = existing.TokenHash,
                ExpiresAt = existing.ExpiresAt,
                CreatedAt = existing.CreatedAt,
                RevokedAt = revokedAt,
                ReplacedByTokenId = replacedByTokenId
            };
    }
}
