using System.Security.Claims;
using Clinic.Application.Auth;
using Clinic.Sync.Mobile.Pull.Records;
using Clinic.Sync.Mobile.Push.Records;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinic.Api.Auth;

[AttributeUsage(AttributeTargets.Method)]
public sealed class MobileSyncAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        long? lastPulledAt = GetLastPulledAt(context);
        ClaimsPrincipal user = context.HttpContext.User;
        bool isAuthenticated = user.Identity?.IsAuthenticated == true;

        if (!isAuthenticated)
        {
            if (lastPulledAt is null or <= 0)
            {
                await next();
                return;
            }

            context.Result = new UnauthorizedResult();
            return;
        }

        string? bodyCustomerId = GetCustomerId(context);
        string? claimCustomerId = user.FindFirst(AuthClaimTypes.CustomerId)?.Value;
        if (string.IsNullOrWhiteSpace(bodyCustomerId) ||
            string.IsNullOrWhiteSpace(claimCustomerId) ||
            !CustomerIdsMatch(bodyCustomerId, claimCustomerId))
        {
            context.Result = new ForbidResult();
            return;
        }

        await next();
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

    private static bool CustomerIdsMatch(string bodyCustomerId, string claimCustomerId) =>
        Guid.TryParse(bodyCustomerId, out Guid bodyId) &&
        Guid.TryParse(claimCustomerId, out Guid claimId) &&
        bodyId == claimId;
}
