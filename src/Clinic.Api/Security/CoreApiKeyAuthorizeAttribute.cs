using Clinic.Application.Auth.Abstractions;
using Clinic.Application.Auth.Security;
using Clinic.Sync.Core.Ack.Records;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Push.Records;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Api.Security;

/// <summary>
/// Gates core (desktop) Watermelon sync via <c>X-Api-Key</c> + customer binding.
/// Protocol shape stays in <c>Clinic.Sync</c>; this attribute only authorizes.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public class CoreApiKeyAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    public const string HeaderName = "X-Api-Key";

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (context.Result is not null)
        {
            await next();
            return;
        }

        string? apiKey = context.HttpContext.Request.Headers[HeaderName].FirstOrDefault();
        if (!ApiKeyHasher.TryHash(apiKey, out string apiKeyHash))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        string? bodyCustomerId = GetCustomerId(context);
        if (!Guid.TryParse(bodyCustomerId, out Guid customerId) || customerId == Guid.Empty)
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        IDevicePairingRepository pairings = context.HttpContext.RequestServices
            .GetRequiredService<IDevicePairingRepository>();

        DevicePairingRecord? pairing = await pairings.GetByApiKeyHashAndCustomerAsync(
            apiKeyHash,
            customerId,
            context.HttpContext.RequestAborted);

        DateTimeOffset now = DateTimeOffset.UtcNow;
        if (pairing is not null)
        {
            if (IsCurrentlyLocked(pairing, now))
            {
                context.Result = new UnauthorizedResult();
                return;
            }

            await next();
            return;
        }

        DevicePairingRecord? anyForKey = await pairings.GetByApiKeyHashAsync(
            apiKeyHash,
            context.HttpContext.RequestAborted);

        if (anyForKey is null ||
            anyForKey.CustomerId is null ||
            anyForKey.CustomerId == Guid.Empty ||
            IsCurrentlyLocked(anyForKey, now))
        {
            context.Result = new UnauthorizedResult();
            return;
        }

        context.Result = new StatusCodeResult(StatusCodes.Status403Forbidden);
    }

    private static string? GetCustomerId(ActionExecutingContext context) =>
        GetPayload(context) switch
        {
            CorePushRequestPayload push => push.CustomerId,
            CorePullRequestPayload pull => pull.CustomerId,
            CoreAckRequestPayload ack => ack.CustomerId,
            _ => null
        };

    private static object? GetPayload(ActionExecutingContext context) =>
        context.ActionArguments.Values.FirstOrDefault(argument =>
            argument is CorePushRequestPayload or CorePullRequestPayload or CoreAckRequestPayload);

    private static bool IsCurrentlyLocked(DevicePairingRecord pairing, DateTimeOffset now) =>
        pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > now);
}
