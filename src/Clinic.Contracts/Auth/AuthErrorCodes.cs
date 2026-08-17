namespace Clinic.Contracts.Auth;

public static class AuthErrorCodes
{
    public const string InvalidCredentials = "INVALID_CREDENTIALS";

    public const string AccountLocked = "ACCOUNT_LOCKED";

    public const string InvalidRefreshToken = "INVALID_REFRESH_TOKEN";

    public const string ProviderNotFound = "PROVIDER_NOT_FOUND";
}
