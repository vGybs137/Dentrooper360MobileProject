using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Application.Security.Authorization;
using Clinic.Sync.Mobile.Pull.Records;
using Clinic.Sync.Mobile.Push.Records;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Api.Security;

/// <summary>
/// Gates Watermelon mobile pull/push. Decision logic lives in
/// <see cref="ISyncAuthorizationService"/> so Phase 3 can replace anonymous bootstrap.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class MobileSyncAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ISyncAuthorizationService authorization =
            context.HttpContext.RequestServices.GetRequiredService<ISyncAuthorizationService>();

        long? lastPulledAt = GetLastPulledAt(context);
        Guid? bodyCustomerId = ParseCustomerId(GetCustomerId(context));
        ClaimsPrincipal user = context.HttpContext.User;

        SyncAuthorizationDecision decision = authorization.EvaluateMobileSync(
            user,
            bodyCustomerId,
            lastPulledAt);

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

    private static long? GetLastPulledAt(ActionExecutingContext context) =>
        GetPayload(context) switch
        {
            MobilePullRequestPayload pull => pull.LastPulledAt,
            MobilePushRequestPayload push => push.LastPulledAt,
            _ => null
        };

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
