using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Security.Audit;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Xunit;

namespace Clinic.Tests.Auth;

public sealed class CoreCustomerAuthServiceTests
{
    private static readonly Guid CustomerId = Guid.Parse("11111111-1111-1111-1111-111111111111");

    [Fact]
    public async Task VerifyAsync_ReturnsSessionWhenCrmAcceptsCustomer()
    {
        CoreCustomerAuthService service = CreateService(CrmCustomerValidationResult.Valid(
            CustomerId.ToString("D"),
            "dentrooper360"));

        ServiceResponse<VerifyCustomerResponse> response = await service.VerifyAsync(
            new VerifyCustomerRequest
            {
                CustomerId = CustomerId.ToString("D"),
                ProductId = "dentrooper360"
            },
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("core-access-token", response.Data!.AccessToken);
        Assert.Equal("core-refresh-token", response.Data.RefreshToken);
        Assert.Equal(CustomerId.ToString("D"), response.Data.CustomerId);
        Assert.Equal("dentrooper360", response.Data.ProductId);
    }

    [Fact]
    public async Task VerifyAsync_Returns403WhenCrmRejectsCustomer()
    {
        CoreCustomerAuthService service = CreateService(CrmCustomerValidationResult.Invalid());

        ServiceResponse<VerifyCustomerResponse> response = await service.VerifyAsync(
            new VerifyCustomerRequest
            {
                CustomerId = CustomerId.ToString("D"),
                ProductId = "dentrooper360"
            },
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(403, response.StatusCode);
        Assert.Equal(AuthErrorCodes.CustomerInvalid, response.Errors![0].Code);
    }

    private static CoreCustomerAuthService CreateService(CrmCustomerValidationResult crmResult) =>
        new(
            new StubCrmClient(crmResult),
            new StubJwtTokenService(),
            new NoOpSessionRefreshTokenService(),
            new NoOpAuthAuditService());

    private sealed class StubCrmClient(CrmCustomerValidationResult result) : ICrmCustomerValidationClient
    {
        public Task<CrmCustomerValidationResult> ValidateAsync(
            string customerId,
            string productId,
            CancellationToken cancellationToken) =>
            Task.FromResult(result);
    }

    private sealed class StubJwtTokenService : IJwtTokenService
    {
        public AccessTokenResult GenerateAccessToken(
            Clinic.Application.Security.Authentication.AuthProviderRecord provider,
            DateTimeOffset issuedAt,
            AccessTokenContext? context = null) =>
            throw new NotSupportedException();

        public CoreSessionTokens GenerateCoreSession(
            Guid customerId,
            string productId,
            DateTimeOffset issuedAt,
            Guid? sessionId = null) =>
            new()
            {
                AccessToken = "core-access-token",
                RefreshToken = "core-refresh-token",
                ExpiresAt = issuedAt.AddHours(6),
                CustomerId = customerId.ToString("D"),
                ProductId = productId,
                SessionId = sessionId ?? Guid.NewGuid()
            };

        public SessionRefreshIdentity? TryReadCoreRefresh(string refreshToken) =>
            refreshToken == "core-refresh-token"
                ? new SessionRefreshIdentity
                {
                    TokenId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa"),
                    SessionId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb"),
                    TokenKind = AuthTokenKinds.CoreRefresh,
                    CustomerId = CustomerId,
                    ProductId = "dentrooper360",
                    TokenHash = "hash",
                    ExpiresAt = DateTimeOffset.UtcNow.AddDays(7)
                }
                : null;

        public DeviceSessionTokens GenerateDeviceSession(
            Guid customerId,
            string productId,
            Guid deviceId,
            DateTimeOffset issuedAt,
            Guid? sessionId = null) =>
            throw new NotSupportedException();

        public SessionRefreshIdentity? TryReadDeviceRefresh(string refreshToken) => null;
    }
}
