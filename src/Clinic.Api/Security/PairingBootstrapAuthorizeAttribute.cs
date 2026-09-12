using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinic.Api.Security;

/// <summary>
/// Placeholder for Phase 3 pairing-authenticated bootstrap catalog pull.
/// Not applied to endpoints yet; keeps the Security API surface complete.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class PairingBootstrapAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    public const string HeaderName = CoreApiKeyAuthorizeAttribute.HeaderName;

    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        context.Result = new StatusCodeResult(StatusCodes.Status501NotImplemented);
        return Task.CompletedTask;
    }
}
