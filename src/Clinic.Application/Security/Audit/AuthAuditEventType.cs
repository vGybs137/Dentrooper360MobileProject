namespace Clinic.Application.Security.Audit;

public enum AuthAuditEventType
{
    LoginSucceeded = 1,
    LoginFailed = 2,
    Logout = 3,
    RefreshSucceeded = 4,
    RefreshReuseDetected = 5,
    PairSucceeded = 6,
    PairFailed = 7,
    ClinicSwitchSucceeded = 8,
    ClinicSwitchFailed = 9,
    BootstrapSyncAuthorized = 10,
    BootstrapSyncDenied = 11,
    MobileSyncDenied = 12,
    PairFirstClinic = 13,
    PairAdditionalClinic = 14,
    ClinicRemoved = 15,
    ClinicUnpairFailed = 16,
    AccountLocked = 17,
    RefreshFailed = 18
}
