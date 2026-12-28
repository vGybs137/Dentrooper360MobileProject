using Microsoft.AspNetCore.Authorization;

namespace Clinic.Api.Security;

public sealed class SessionContextRequirement(SessionRequirementKind kind) : IAuthorizationRequirement
{
    public SessionRequirementKind Kind { get; } = kind;
}
