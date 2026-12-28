using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Security.Tokens;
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
                ProductId = "dentrooper360",
                InstallationId = "node-1"
            },
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(200, response.StatusCode);
        Assert.Equal("core-access-token", response.Data!.AccessToken);
        Assert.Equal("core-opaque-refresh", response.Data.RefreshToken);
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

    [Fact]
    public async Task VerifyAsync_Returns503WhenCrmIsUnavailable()
    {
        CoreCustomerAuthService service = CreateService(CrmCustomerValidationResult.Unavailable());

        ServiceResponse<VerifyCustomerResponse> response = await service.VerifyAsync(
            new VerifyCustomerRequest
            {
                CustomerId = CustomerId.ToString("D"),
                ProductId = "dentrooper360"
            },
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(503, response.StatusCode);
        Assert.Equal(AuthErrorCodes.CustomerValidationUnavailable, response.Errors![0].Code);
    }

    private static CoreCustomerAuthService CreateService(CrmCustomerValidationResult crmResult) =>
        new(
            new StubCrmClient(crmResult),
            new StubSessionRefreshTokenService(),
            new NoOpAuthAuditService(),
            TimeProvider.System);

    private sealed class StubCrmClient(CrmCustomerValidationResult result) : ICrmCustomerValidationClient
    {
        public Task<CrmCustomerValidationResult> ValidateAsync(
            string customerId,
            string productId,
            CancellationToken cancellationToken) =>
            Task.FromResult(result);
    }

    private sealed class StubSessionRefreshTokenService : ISessionRefreshTokenService
    {
        public Task<CoreSessionTokens> IssueCoreSessionAsync(
            Guid customerId,
            string productId,
            string? installationId,
            CancellationToken cancellationToken) =>
            Task.FromResult(new CoreSessionTokens
            {
                AccessToken = "core-access-token",
                RefreshToken = "core-opaque-refresh",
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(60),
                RefreshExpiresAt = DateTimeOffset.UtcNow.AddDays(90),
                CustomerId = customerId.ToString("D"),
                ProductId = productId,
                InstallationId = installationId,
                SessionId = Guid.NewGuid()
            });

        public Task<DeviceSessionTokens> IssueDeviceSessionAsync(
            Guid registrationId,
            Guid customerId,
            string productId,
            Guid deviceId,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<SessionRefreshInspection> RotateAsync(
            string rawRefreshToken,
            CancellationToken cancellationToken,
            Guid? expectedDeviceId = null) =>
            throw new NotSupportedException();

        public Task<SessionRefreshIdentity?> RevokeByRefreshTokenAsync(
            string rawRefreshToken,
            string reason,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<bool> RevokeSessionFamilyAsync(
            Guid sessionId,
            string reason,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}
