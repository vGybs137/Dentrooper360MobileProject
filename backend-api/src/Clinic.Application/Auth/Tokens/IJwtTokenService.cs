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

    /// <summary>Validates a core refresh JWT. Does not check the server revocation record.</summary>
    SessionRefreshIdentity? TryReadCoreRefresh(string refreshToken);

    DeviceSessionTokens GenerateDeviceSession(
        Guid customerId,
        string productId,
        Guid deviceId,
        DateTimeOffset issuedAt,
        Guid? sessionId = null);

    /// <summary>Validates a device refresh JWT. Does not check the server revocation record.</summary>
    SessionRefreshIdentity? TryReadDeviceRefresh(string refreshToken);
}
