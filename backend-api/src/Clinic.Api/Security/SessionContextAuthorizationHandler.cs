using Clinic.Application.Security.Sessions;
using Microsoft.AspNetCore.Authorization;

namespace Clinic.Api.Security;

public sealed class SessionContextAuthorizationHandler(IAuthContextAccessor authContext)
    : AuthorizationHandler<SessionContextRequirement>
{
    private readonly IAuthContextAccessor _authContext = authContext;

    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        SessionContextRequirement requirement)
    {
        bool satisfied = requirement.Kind switch
        {
            SessionRequirementKind.Core => _authContext.Core is not null,
            SessionRequirementKind.Device => _authContext.Device is not null,
            SessionRequirementKind.Operator => _authContext.Device is not null
                && _authContext.Operator is not null,
            SessionRequirementKind.CoreOrDevice => _authContext.Core is not null
                || _authContext.Device is not null,
            _ => false
        };

        if (satisfied)
            context.Succeed(requirement);

        return Task.CompletedTask;
    }
}
