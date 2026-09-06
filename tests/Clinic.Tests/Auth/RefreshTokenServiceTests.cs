using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Options;
using Clinic.Application.Auth.Security;
using Clinic.Application.Auth.Tokens;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class RefreshTokenServiceTests
{
    [Fact]
    public async Task IssueAsync_PersistsHashedTokenAndReturnsRawValue()
    {
        FakeRefreshTokenRepository repository = new();
        RefreshTokenService service = CreateService(repository);
        DateTimeOffset issuedAt = new(2026, 8, 17, 12, 0, 0, TimeSpan.Zero);

        IssuedRefreshToken issued = await service.IssueAsync("provider-1", Guid.NewGuid(), issuedAt, CancellationToken.None);

        Assert.False(string.IsNullOrWhiteSpace(issued.RawToken));
        Assert.Equal(issuedAt.AddDays(7), issued.ExpiresAt);
        Assert.Single(repository.Tokens);
        Assert.Equal(RefreshTokenGenerator.HashToken(issued.RawToken), repository.Tokens[0].TokenHash);
        Assert.NotEqual(issued.RawToken, repository.Tokens[0].TokenHash);
    }

    [Fact]
    public async Task ValidateAndRotateAsync_RevokesOldTokenAndIssuesReplacement()
    {
        FakeRefreshTokenRepository repository = new();
        RefreshTokenService service = CreateService(repository);
        DateTimeOffset issuedAt = new(2026, 8, 17, 12, 0, 0, TimeSpan.Zero);
        Guid customerId = Guid.NewGuid();

        IssuedRefreshToken original = await service.IssueAsync("provider-1", customerId, issuedAt, CancellationToken.None);
        IssuedRefreshToken? rotated = await service.ValidateAndRotateAsync(
            original.RawToken,
            issuedAt.AddMinutes(1),
            CancellationToken.None);

        Assert.NotNull(rotated);
        Assert.NotEqual(original.RawToken, rotated.RawToken);
        Assert.Equal(original.ProviderId, rotated.ProviderId);
        Assert.Equal(2, repository.Tokens.Count);
        Assert.NotNull(repository.Tokens[0].RevokedAt);
        Assert.Equal(rotated.TokenId, repository.Tokens[0].ReplacedByTokenId);
        Assert.Null(repository.Tokens[1].RevokedAt);
    }

    [Fact]
    public async Task ValidateAndRotateAsync_ReturnsNullForUnknownToken()
    {
        RefreshTokenService service = CreateService(new FakeRefreshTokenRepository());

        IssuedRefreshToken? rotated = await service.ValidateAndRotateAsync(
            "missing-token",
            DateTimeOffset.UtcNow,
            CancellationToken.None);

        Assert.Null(rotated);
    }

    private static RefreshTokenService CreateService(IRefreshTokenRepository repository) =>
        new(
            repository,
            Options.Create(new JwtOptions
            {
                Secret = "test-jwt-secret-at-least-32-characters-long",
                Issuer = "Clinic.Api",
                Audience = "Clinic.Mobile",
                AccessTokenLifetimeMinutes = 15,
                RefreshTokenLifetimeDays = 7
            }));

    private sealed class FakeRefreshTokenRepository : IRefreshTokenRepository
    {
        public List<RefreshTokenRecord> Tokens { get; } = [];

        public Task CreateAsync(RefreshTokenRecord token, CancellationToken cancellationToken)
        {
            Tokens.Add(token);
            return Task.CompletedTask;
        }

        public Task<RefreshTokenRecord?> FindValidByHashAsync(
            string tokenHash,
            DateTimeOffset now,
            CancellationToken cancellationToken)
        {
            RefreshTokenRecord? token = Tokens.FirstOrDefault(item =>
                item.TokenHash == tokenHash &&
                item.RevokedAt is null &&
                item.ExpiresAt > now);

            return Task.FromResult(token);
        }

        public Task RevokeAsync(
            Guid tokenId,
            DateTimeOffset revokedAt,
            Guid? replacedByTokenId,
            CancellationToken cancellationToken)
        {
            int index = Tokens.FindIndex(item => item.Id == tokenId);
            if (index >= 0)
            {
                RefreshTokenRecord existing = Tokens[index];
                Tokens[index] = new RefreshTokenRecord
                {
                    Id = existing.Id,
                    CustomerId = existing.CustomerId,
                    ProviderId = existing.ProviderId,
                    TokenHash = existing.TokenHash,
                    ExpiresAt = existing.ExpiresAt,
                    CreatedAt = existing.CreatedAt,
                    RevokedAt = revokedAt,
                    ReplacedByTokenId = replacedByTokenId
                };
            }

            return Task.CompletedTask;
        }

        public Task RevokeAllForProviderAsync(
            string providerId,
            DateTimeOffset revokedAt,
            CancellationToken cancellationToken) =>
            Task.CompletedTask;
    }
}
