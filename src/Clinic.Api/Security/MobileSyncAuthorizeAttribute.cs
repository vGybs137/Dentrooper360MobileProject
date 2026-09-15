using System.Security.Claims;
using Clinic.Application.Security.Authorization;
using Clinic.Sync.Mobile.Pull.Records;
using Clinic.Sync.Mobile.Push.Records;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Api.Security;

/// <summary>
/// Gates Watermelon mobile pull/push. Requires JWT with matching body <c>customer_id</c>
/// for every call, including the first sync after login.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class MobileSyncAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ISyncAuthorizationService authorization =
            context.HttpContext.RequestServices.GetRequiredService<ISyncAuthorizationService>();

        Guid? bodyCustomerId = ParseCustomerId(GetCustomerId(context));
        ClaimsPrincipal user = context.HttpContext.User;

        SyncAuthorizationDecision decision = authorization.EvaluateMobileSync(
            user,
            bodyCustomerId,
            lastPulledAt: null);

        switch (decision.Status)
        {
            case SyncAuthorizationStatus.Allowed:
                await next();
                return;
            case SyncAuthorizationStatus.Forbidden:
                context.Result = new ForbidResult();
                return;
            default:
                context.Result = new UnauthorizedResult();
                return;
        }
    }

    private static string? GetCustomerId(ActionExecutingContext context) =>
        GetPayload(context) switch
        {
            MobilePullRequestPayload pull => pull.CustomerId,
            MobilePushRequestPayload push => push.CustomerId,
            _ => null
        };

    private static object? GetPayload(ActionExecutingContext context) =>
        context.ActionArguments.Values.FirstOrDefault(argument =>
            argument is MobilePullRequestPayload or MobilePushRequestPayload);

    private static Guid? ParseCustomerId(string? customerId) =>
        Guid.TryParse(customerId, out Guid parsed) ? parsed : null;
}
