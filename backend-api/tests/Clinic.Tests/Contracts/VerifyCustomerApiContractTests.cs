using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Text.Json;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Contracts.Auth;
using Clinic.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Clinic.Tests.Contracts;

public sealed class VerifyCustomerApiContractTests : IClassFixture<CorePushWebApplicationFactory>
{
    private readonly CorePushWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public VerifyCustomerApiContractTests(CorePushWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClientAndEnsureDatabase();
    }

    [Fact]
    public async Task VerifyCustomer_ValidCrmCustomer_ReturnsCoreJwtSession()
    {
        Guid customerId = Guid.NewGuid();
        const string productId = "dentrooper360";

        var (response, body) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/verify-customer?customerId={customerId}&productId={productId}",
            apiKey: FakeCrmCustomerValidationClient.ApiKey);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(body.RootElement.GetProperty("success").GetBoolean());

        JsonElement data = CorePushHttp.Data(body);
        string accessToken = data.GetProperty("access_token").GetString()!;
        string refreshToken = data.GetProperty("refresh_token").GetString()!;
        Assert.False(string.IsNullOrWhiteSpace(accessToken));
        Assert.False(string.IsNullOrWhiteSpace(refreshToken));
        DateTimeOffset expiresAt = data.GetProperty("expires_at").GetDateTimeOffset();
        Assert.InRange(expiresAt, DateTimeOffset.UtcNow.AddHours(5.9), DateTimeOffset.UtcNow.AddHours(6.1));
        Assert.Equal(customerId.ToString("D"), data.GetProperty("customer_id").GetString());
        Assert.Equal(productId, data.GetProperty("product_id").GetString());
        Assert.False(data.TryGetProperty("user", out _));

        JwtSecurityToken jwt = new JwtSecurityTokenHandler().ReadJwtToken(accessToken);
        Assert.Equal(customerId.ToString("D"), jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.CustomerId).Value);
        Assert.Equal(productId, jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.ProductId).Value);
        Assert.Equal(AuthTokenKinds.Core, jwt.Claims.Single(claim => claim.Type == SecurityClaimTypes.TokenKind).Value);

        AuthAuditTestHelpers.AssertLatestEvent(_factory, AuthAuditEventType.CustomerVerifySucceeded, succeeded: true);
    }

    [Fact]
    public async Task VerifyCustomer_IssuesJwtThatAuthorizesCorePush()
    {
        Guid customerId = Guid.NewGuid();
        var (verifyResponse, verifyBody) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/verify-customer?customerId={customerId}&productId=dentrooper360",
            apiKey: FakeCrmCustomerValidationClient.ApiKey);

        Assert.Equal(HttpStatusCode.OK, verifyResponse.StatusCode);
        string accessToken = CorePushHttp.Data(verifyBody).GetProperty("access_token").GetString()!;

        var (pushResponse, _) = await CorePushHttp.PostPushAsync(
            _client,
            CorePushHttp.PushRequest(customerId, Guid.NewGuid(), """{ "titles": { "created": [] } }"""),
            attachCoreAuth: false,
            bearerToken: accessToken);

        Assert.Equal(HttpStatusCode.OK, pushResponse.StatusCode);
    }

    [Fact]
    public async Task VerifyCustomer_RefreshTokenRotatesCoreSession()
    {
        Guid customerId = Guid.NewGuid();
        var (_, verifyBody) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/verify-customer?customerId={customerId}&productId=dentrooper360",
            apiKey: FakeCrmCustomerValidationClient.ApiKey);

        string refreshToken = CorePushHttp.Data(verifyBody).GetProperty("refresh_token").GetString()!;
        var (refreshResponse, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");

        Assert.Equal(HttpStatusCode.OK, refreshResponse.StatusCode);
        JsonElement data = CorePushHttp.Data(refreshBody);
        Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("access_token").GetString()));
        Assert.NotEqual(refreshToken, data.GetProperty("refresh_token").GetString());
        Assert.False(data.TryGetProperty("user", out JsonElement user) && user.ValueKind is JsonValueKind.Object);
    }

    [Fact]
    public async Task VerifyCustomer_LogoutRevokesCoreRefreshToken()
    {
        Guid customerId = Guid.NewGuid();
        var (_, verifyBody) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/verify-customer?customerId={customerId}&productId=dentrooper360",
            apiKey: FakeCrmCustomerValidationClient.ApiKey);
        string refreshToken = CorePushHttp.Data(verifyBody).GetProperty("refresh_token").GetString()!;

        var (logoutResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/logout",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");
        Assert.Equal(HttpStatusCode.NoContent, logoutResponse.StatusCode);

        var (refreshResponse, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{refreshToken}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, refreshResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(refreshBody));
    }

    [Fact]
    public async Task VerifyCustomer_ReuseOfRotatedCoreRefreshRevokesTheReplacement()
    {
        Guid customerId = Guid.NewGuid();
        var (_, verifyBody) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/verify-customer?customerId={customerId}&productId=dentrooper360",
            apiKey: FakeCrmCustomerValidationClient.ApiKey);
        string originalRefresh = CorePushHttp.Data(verifyBody).GetProperty("refresh_token").GetString()!;

        var (_, refreshBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}" }""");
        string rotatedRefresh = CorePushHttp.Data(refreshBody).GetProperty("refresh_token").GetString()!;

        var (reuseResponse, _) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{originalRefresh}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, reuseResponse.StatusCode);

        var (successorResponse, successorBody) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{rotatedRefresh}}" }""");
        Assert.Equal(HttpStatusCode.Unauthorized, successorResponse.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(successorBody));
    }

    [Fact]
    public async Task Refresh_SignedCoreRefreshWithoutServerRecord_IsRejected()
    {
        using IServiceScope scope = _factory.Services.CreateScope();
        IJwtTokenService tokens = scope.ServiceProvider.GetRequiredService<IJwtTokenService>();
        CoreSessionTokens session = tokens.GenerateCoreSession(
            Guid.NewGuid(),
            "dentrooper360",
            DateTimeOffset.UtcNow);

        var (response, body) = await CorePushHttp.PostJsonAsync(
            _client,
            "/api/auth/refresh",
            $$"""{ "refresh_token": "{{session.RefreshToken}}" }""");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(AuthErrorCodes.InvalidRefreshToken, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task VerifyCustomer_MissingApiKey_Returns401()
    {
        var (response, _) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/verify-customer?customerId={Guid.NewGuid()}&productId=dentrooper360");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task VerifyCustomer_InvalidCustomer_Returns403()
    {
        var (response, body) = await CorePushHttp.GetJsonAsync(
            _client,
            $"/api/auth/verify-customer?customerId={FakeCrmCustomerValidationClient.InvalidCustomerId}&productId=dentrooper360",
            apiKey: FakeCrmCustomerValidationClient.ApiKey);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains(AuthErrorCodes.CustomerInvalid, CorePushHttp.ErrorCodes(body));
    }

    [Fact]
    public async Task VerifyCustomer_MissingCustomerId_Returns422()
    {
        var (response, body) = await CorePushHttp.GetJsonAsync(
            _client,
            "/api/auth/verify-customer?productId=dentrooper360",
            apiKey: FakeCrmCustomerValidationClient.ApiKey);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Contains("AUTH_CUSTOMER_ID_REQUIRED", CorePushHttp.ErrorCodes(body));
    }
}
