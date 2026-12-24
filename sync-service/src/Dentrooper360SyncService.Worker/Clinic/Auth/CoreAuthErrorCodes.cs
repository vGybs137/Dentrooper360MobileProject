namespace Dentrooper360SyncService.Worker.Clinic.Auth;

/// <summary>
/// Clinic API <c>errors[].code</c> values that drive Core session decisions.
/// Mirrors the backend contract in <c>backend-api/src/Clinic.Api/Security/MODULE.md</c>.
/// </summary>
public static class CoreAuthErrorCodes
{
    public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";

    public const string AccessTokenExpired = "ACCESS_TOKEN_EXPIRED";

    public const string InvalidAccessToken = "INVALID_ACCESS_TOKEN";

    public const string SessionExpired = "SESSION_EXPIRED";

    public const string SessionRevoked = "SESSION_REVOKED";

    public const string InvalidRefreshToken = "INVALID_REFRESH_TOKEN";

    public const string RefreshTokenExpired = "REFRESH_TOKEN_EXPIRED";

    public const string RefreshTokenReuseDetected = "REFRESH_TOKEN_REUSE_DETECTED";

    public const string InvalidApiKey = "INVALID_API_KEY";

    public const string CustomerInvalid = "CUSTOMER_INVALID";

    public const string CustomerValidationUnavailable = "CUSTOMER_VALIDATION_UNAVAILABLE";
}
