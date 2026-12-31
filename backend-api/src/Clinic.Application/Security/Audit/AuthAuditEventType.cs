namespace Clinic.Application.Security.Audit;

public enum AuthAuditEventType
{
    LoginSucceeded = 1,
    LoginFailed = 2,
    Logout = 3,
    RefreshSucceeded = 4,
    RefreshReuseDetected = 5,
    PairFailed = 7,
    ClinicSwitchSucceeded = 8,
    ClinicSwitchFailed = 9,
    MobileSyncDenied = 12,
    PairFirstClinic = 13,
    PairAdditionalClinic = 14,
    ClinicRemoved = 15,
    ClinicUnpairFailed = 16,
    AccountLocked = 17,
    RefreshFailed = 18,
    CustomerVerifySucceeded = 19,
    CustomerVerifyFailed = 20,
    CoreSyncDenied = 21,
    RegistrationRecoverySucceeded = 22,
    RegistrationRecoveryFailed = 23,
    RegistrationRecoveryReuseDetected = 24,
    CurrentUserSucceeded = 25,
    CurrentUserFailed = 26,
    OperatorSessionValidationFailed = 27
}
