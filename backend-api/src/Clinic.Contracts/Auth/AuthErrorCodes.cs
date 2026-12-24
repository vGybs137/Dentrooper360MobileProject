namespace Clinic.Contracts.Auth;

public static class AuthErrorCodes
{
    public const string AuthenticationRequired = "AUTHENTICATION_REQUIRED";

    public const string InvalidAccessToken = "INVALID_ACCESS_TOKEN";

    public const string AccessTokenExpired = "ACCESS_TOKEN_EXPIRED";

    public const string SessionExpired = "SESSION_EXPIRED";

    public const string InvalidApiKey = "INVALID_API_KEY";

    public const string InvalidCredentials = "INVALID_CREDENTIALS";

    public const string AccountLocked = "ACCOUNT_LOCKED";

    public const string ProviderDeactivated = "PROVIDER_DEACTIVATED";

    public const string InvalidRefreshToken = "INVALID_REFRESH_TOKEN";

    public const string RefreshTokenExpired = "REFRESH_TOKEN_EXPIRED";

    public const string ProviderNotFound = "PROVIDER_NOT_FOUND";

    public const string PairingFailed = "PAIRING_FAILED";

    public const string DeviceLocked = "DEVICE_LOCKED";

    public const string MaxDevicesReached = "MAX_DEVICES_REACHED";

    public const string MaxCustomersReached = "MAX_CUSTOMERS_REACHED";

    public const string DeviceAlreadyPaired = "DEVICE_ALREADY_PAIRED";

    public const string ApiKeyAlreadyInUse = "API_KEY_ALREADY_IN_USE";

    public const string ClinicMembershipNotFound = "CLINIC_MEMBERSHIP_NOT_FOUND";

    public const string ClinicSwitchForbidden = "CLINIC_SWITCH_FORBIDDEN";

    public const string DeviceNotPaired = "DEVICE_NOT_PAIRED";

    public const string DeviceSessionRequired = "DEVICE_SESSION_REQUIRED";

    public const string DeviceSessionMismatch = "DEVICE_SESSION_MISMATCH";

    public const string RefreshTokenReuseDetected = "REFRESH_TOKEN_REUSE_DETECTED";

    public const string ClinicNotPairedOnDevice = "CLINIC_NOT_PAIRED_ON_DEVICE";

    public const string CustomerInvalid = "CUSTOMER_INVALID";

    public const string CustomerValidationUnavailable = "CUSTOMER_VALIDATION_UNAVAILABLE";

    public const string CustomerMismatch = "CUSTOMER_MISMATCH";

    public const string InsufficientPermissions = "INSUFFICIENT_PERMISSIONS";

    public const string ProviderSessionRequired = "PROVIDER_SESSION_REQUIRED";

    public const string ProviderSessionInvalid = "PROVIDER_SESSION_INVALID";

    public const string ProviderSessionExpired = "PROVIDER_SESSION_EXPIRED";

    public const string ProviderSessionRevoked = "PROVIDER_SESSION_REVOKED";

    public const string ProviderSessionMismatch = "PROVIDER_SESSION_MISMATCH";

    public const string SessionRevoked = "SESSION_REVOKED";

    public const string InvalidRecoveryCredential = "INVALID_RECOVERY_CREDENTIAL";

    public const string RecoveryCredentialExpired = "RECOVERY_CREDENTIAL_EXPIRED";

    public const string RecoveryCredentialRevoked = "RECOVERY_CREDENTIAL_REVOKED";

    public const string RecoveryCredentialReuseDetected = "RECOVERY_CREDENTIAL_REUSE_DETECTED";

    public const string RecoverySessionNotExpired = "RECOVERY_SESSION_NOT_EXPIRED";
}
