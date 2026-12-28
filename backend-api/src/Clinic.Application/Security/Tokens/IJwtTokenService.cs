namespace Clinic.Application.Security.Tokens;

public interface IJwtTokenService
{
    AccessTokenResult GenerateCoreAccessToken(
        Guid sessionId,
        Guid customerId,
        string productId,
        string? installationId = null);

    AccessTokenResult GenerateDeviceAccessToken(
        Guid sessionId,
        Guid registrationId,
        Guid customerId,
        string productId,
        Guid deviceId);
}
