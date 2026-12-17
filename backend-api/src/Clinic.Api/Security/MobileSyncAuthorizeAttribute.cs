using Clinic.Contracts.Sync.Mobile.Photos;
using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Contracts.Sync.Mobile.Pull;
using System.Security.Claims;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authorization;
using Clinic.Sync.Mobile.Photos;
using Clinic.Sync.Mobile.Push.Records;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.DependencyInjection;

namespace Clinic.Api.Security;

/// <summary>
/// Gates Watermelon mobile pull/push. Requires a device JWT whose <c>customer_id</c>
/// matches the body and a live pairing for that device and clinic.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class MobileSyncAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ISyncAuthorizationService authorization =
            context.HttpContext.RequestServices.GetRequiredService<ISyncAuthorizationService>();
        IAuthAuditService audit =
            context.HttpContext.RequestServices.GetRequiredService<IAuthAuditService>();

        Guid? bodyCustomerId = ParseCustomerId(GetCustomerId(context));
        ClaimsPrincipal user = context.HttpContext.User;

        SyncAuthorizationDecision decision = authorization.EvaluateMobileSync(
            user,
            bodyCustomerId,
            lastPulledAt: null);

        switch (decision.Status)
        {
            case SyncAuthorizationStatus.Allowed:
                if (!await IsDevicePairedAsync(context, user))
                {
                    await RecordDeniedAsync(
                        audit,
                        user,
                        bodyCustomerId,
                        "device_not_paired",
                        context.HttpContext.RequestAborted);
                    context.Result = new ForbidResult();
                    return;
                }

                await next();
                return;
            case SyncAuthorizationStatus.Forbidden:
                await RecordDeniedAsync(
                    audit,
                    user,
                    bodyCustomerId,
                    "customer_mismatch",
                    context.HttpContext.RequestAborted);
                context.Result = new ForbidResult();
                return;
            default:
                await RecordDeniedAsync(
                    audit,
                    user,
                    bodyCustomerId,
                    "unauthenticated",
                    context.HttpContext.RequestAborted);
                context.Result = new UnauthorizedResult();
                return;
        }
    }

    private static async Task RecordDeniedAsync(
        IAuthAuditService audit,
        ClaimsPrincipal user,
        Guid? bodyCustomerId,
        string reason,
        CancellationToken cancellationToken)
    {
        string? providerId = user.FindFirst(System.IdentityModel.Tokens.Jwt.JwtRegisteredClaimNames.Sub)?.Value
            ?? user.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        string? claimCustomer = user.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        Guid? claimCustomerId = Guid.TryParse(claimCustomer, out Guid parsed) ? parsed : null;

        await audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.MobileSyncDenied,
                OccurredAt = DateTimeOffset.UtcNow,
                ProviderId = providerId,
                CustomerId = bodyCustomerId ?? claimCustomerId,
                DeviceId = user.FindFirst(SecurityClaimTypes.DeviceId)?.Value,
                Succeeded = false,
                FailureReason = reason,
                Metadata = new Dictionary<string, string>
                {
                    ["claim_customer_id"] = claimCustomer ?? string.Empty,
                    ["body_customer_id"] = bodyCustomerId?.ToString() ?? string.Empty
                }
            },
            cancellationToken);
    }

    private static async Task<bool> IsDevicePairedAsync(ActionExecutingContext context, ClaimsPrincipal user)
    {
        string? deviceValue = user.FindFirst(SecurityClaimTypes.DeviceId)?.Value;
        string? customerValue = user.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        if (!Guid.TryParse(deviceValue, out Guid deviceId) ||
            deviceId == Guid.Empty ||
            !Guid.TryParse(customerValue, out Guid customerId) ||
            customerId == Guid.Empty)
        {
            return false;
        }

        IDevicePairingRepository pairings =
            context.HttpContext.RequestServices.GetRequiredService<IDevicePairingRepository>();
        DevicePairingRecord? pairing = await pairings.GetByDeviceAndCustomerAsync(
            deviceId,
            customerId,
            context.HttpContext.RequestAborted);

        return pairing is not null && pairing.PairedAt is not null;
    }

    private static string? GetCustomerId(ActionExecutingContext context) =>
        GetPayload(context) switch
        {
            MobilePullRequestPayload pull => pull.CustomerId,
            MobilePushRequestPayload push => push.CustomerId,
            MobilePatientPhotoRequestPayload photos => photos.CustomerId,
            _ => null
        };

    private static object? GetPayload(ActionExecutingContext context) =>
        context.ActionArguments.Values.FirstOrDefault(argument =>
            argument is MobilePullRequestPayload
                or MobilePushRequestPayload
                or MobilePatientPhotoRequestPayload);

    private static Guid? ParseCustomerId(string? customerId) =>
        Guid.TryParse(customerId, out Guid parsed) ? parsed : null;
}
