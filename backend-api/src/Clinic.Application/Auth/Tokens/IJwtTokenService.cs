using Clinic.Application.Auth.Abstractions;

namespace Clinic.Application.Auth.Tokens;

public interface IJwtTokenService
{
    AccessTokenResult GenerateAccessToken(
        AuthProviderRecord provider,
        DateTimeOffset issuedAt,
        AccessTokenContext? context = null);

    CoreSessionTokens GenerateCoreSession(
        Guid customerId,
        string productId,
        DateTimeOffset issuedAt,
        Guid? sessionId = null);

    CoreSessionTokens? TryRefreshCoreSession(string refreshToken, DateTimeOffset now);

    DeviceSessionTokens GenerateDeviceSession(
        Guid customerId,
        string productId,
        Guid deviceId,
        DateTimeOffset issuedAt,
        Guid? sessionId = null);

    DeviceSessionTokens? TryRefreshDeviceSession(string refreshToken, DateTimeOffset now);
}
