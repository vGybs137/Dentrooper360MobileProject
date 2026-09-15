using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinic.Api.Security;

/// <summary>
/// Unused stub. Pairing bootstrap catalog sync was dropped from the plan;
/// mobile sync always uses JWT via <see cref="MobileSyncAuthorizeAttribute"/>.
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
