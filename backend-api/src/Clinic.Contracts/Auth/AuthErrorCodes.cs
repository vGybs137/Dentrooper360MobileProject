namespace Clinic.Contracts.Auth;

public static class AuthErrorCodes
{
    public const string InvalidCredentials = "INVALID_CREDENTIALS";

    public const string AccountLocked = "ACCOUNT_LOCKED";

    public const string InvalidRefreshToken = "INVALID_REFRESH_TOKEN";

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

    public const string ProviderSessionRequired = "PROVIDER_SESSION_REQUIRED";

    public const string ProviderSessionInvalid = "PROVIDER_SESSION_INVALID";

    public const string ProviderSessionMismatch = "PROVIDER_SESSION_MISMATCH";

    public const string SessionRevoked = "SESSION_REVOKED";
}
