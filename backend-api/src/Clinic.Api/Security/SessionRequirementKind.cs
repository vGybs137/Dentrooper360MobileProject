namespace Clinic.Api.Security;

public enum SessionRequirementKind
{
    Core = 1,
    Device = 2,
    Provider = 3,
    CoreOrDevice = 4
}
