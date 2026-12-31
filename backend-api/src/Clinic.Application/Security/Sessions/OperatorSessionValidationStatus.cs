namespace Clinic.Application.Security.Sessions;

public enum OperatorSessionValidationStatus
{
    Valid = 1,
    Invalid = 2,
    Expired = 3,
    Revoked = 4,
    BindingMismatch = 5,
    ProviderDeactivated = 6,
    OperatorLocked = 7
}
