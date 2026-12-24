using Clinic.Application.Security.Options;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Contracts.Auth;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.Options;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class SessionRefreshTokenServiceTests
{
    private static readonly DateTimeOffset IssuedAt = new(2026, 12, 23, 12, 0, 0, TimeSpan.Zero);
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid DeviceId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid RegistrationId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task IssueCoreSessionAsync_StoresOnlyTokenHashAndApplies90DayInactivityAnd60MinuteJwt()
    {
        ManualTimeProvider clock = new(IssuedAt);
        FakeSessionRefreshRepository repository = new();
        SessionRefreshTokenService service = CreateService(repository, clock);

        CoreSessionTokens issued = await service.IssueCoreSessionAsync(
            CustomerId,
            "dentrooper360",
            "install-01",
            CancellationToken.None);

        Assert.True(RefreshTokenGenerator.IsWellFormedOpaqueToken(issued.RefreshToken));
        Assert.Equal(IssuedAt.AddMinutes(60), issued.ExpiresAt);
        Assert.Equal(IssuedAt.AddDays(90), issued.RefreshExpiresAt);

        SessionRefreshTokenRecord stored = Assert.Single(repository.Tokens);
        Assert.NotEqual(issued.RefreshToken, stored.TokenHash);
        Assert.Equal(RefreshTokenGenerator.HashToken(issued.RefreshToken), stored.TokenHash);
        Assert.Equal(IssuedAt.AddDays(90), stored.ExpiresAt);
        Assert.Equal("install-01", repository.CoreSessions[0].InstallationId);
    }

    [Fact]
    public async Task IssueDeviceSessionAsync_StoresOnlyTokenHashAndApplies30DayInactivityAnd10MinuteJwt()
    {
        ManualTimeProvider clock = new(IssuedAt);
        FakeSessionRefreshRepository repository = new();
        SessionRefreshTokenService service = CreateService(repository, clock);

        DeviceSessionTokens issued = await service.IssueDeviceSessionAsync(
            RegistrationId,
            CustomerId,
            "dentrooper360",
            DeviceId,
            CancellationToken.None);

        Assert.True(RefreshTokenGenerator.IsWellFormedOpaqueToken(issued.RefreshToken));
        Assert.Equal(IssuedAt.AddMinutes(10), issued.ExpiresAt);
        Assert.Equal(IssuedAt.AddDays(30), issued.RefreshExpiresAt);

        SessionRefreshTokenRecord stored = Assert.Single(repository.Tokens);
        Assert.NotEqual(issued.RefreshToken, stored.TokenHash);
        Assert.Equal(RefreshTokenGenerator.HashToken(issued.RefreshToken), stored.TokenHash);
        Assert.Equal(RegistrationId, repository.DeviceSessions[0].DevicePairingId);
    }

    [Fact]
    public async Task RotateAsync_RejectsLegacyJwtFormattedRefreshTokensWithoutQueryingRepository()
    {
        ManualTimeProvider clock = new(IssuedAt);
        FakeSessionRefreshRepository repository = new();
        SessionRefreshTokenService service = CreateService(repository, clock);

        SessionRefreshInspection result = await service.RotateAsync(
            "eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIn0.signature",
            CancellationToken.None);

        Assert.Equal(SessionRefreshStatus.Invalid, result.Status);
        Assert.Equal(0, repository.RotateCalls);
    }

    private static SessionRefreshTokenService CreateService(
        ISessionRefreshTokenRepository repository,
        TimeProvider clock)
    {
        IOptions<JwtOptions> jwt = Options.Create(TestJwt.CreateOptions());
        return new SessionRefreshTokenService(
            repository,
            new JwtTokenService(jwt, clock),
            jwt,
            clock);
    }

    private sealed class FakeSessionRefreshRepository : ISessionRefreshTokenRepository
    {
        public List<CoreSessionRecord> CoreSessions { get; } = [];

        public List<DeviceSessionRecord> DeviceSessions { get; } = [];

        public List<SessionRefreshTokenRecord> Tokens { get; } = [];

        public int RotateCalls { get; private set; }

        public Task CreateCoreSessionAsync(
            CoreSessionRecord session,
            SessionRefreshTokenRecord initialRefreshToken,
            CancellationToken cancellationToken)
        {
            CoreSessions.Add(session);
            Tokens.Add(initialRefreshToken);
            return Task.CompletedTask;
        }

        public Task CreateDeviceSessionAsync(
            DeviceSessionRecord session,
            SessionRefreshTokenRecord initialRefreshToken,
            CancellationToken cancellationToken)
        {
            DeviceSessions.Add(session);
            Tokens.Add(initialRefreshToken);
            return Task.CompletedTask;
        }

        public Task<SessionRefreshInspection> RotateByHashAsync(
            string tokenHash,
            DateTimeOffset nowUtc,
            TimeSpan coreRefreshInactivity,
            TimeSpan deviceRefreshInactivity,
            Guid replacementTokenId,
            string replacementTokenHash,
            CancellationToken cancellationToken,
            Guid? expectedDeviceId = null)
        {
            RotateCalls++;
            return Task.FromResult(new SessionRefreshInspection
            {
                Status = SessionRefreshStatus.Invalid
            });
        }

        public Task<SessionRefreshIdentity?> RevokeFamilyByRefreshHashAsync(
            string tokenHash,
            DateTimeOffset revokedAt,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult<SessionRefreshIdentity?>(null);

        public Task<bool> RevokeFamilyBySessionIdAsync(
            Guid sessionId,
            DateTimeOffset revokedAt,
            string reason,
            CancellationToken cancellationToken) =>
            Task.FromResult(false);
    }
}
