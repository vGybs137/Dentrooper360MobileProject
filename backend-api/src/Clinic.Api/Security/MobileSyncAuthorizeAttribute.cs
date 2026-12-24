using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authorization;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Contracts.Sync.Mobile.Photos;
using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Contracts.Sync.Mobile.Push;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinic.Api.Security;

/// <summary>
/// Gates Watermelon mobile pull/push. Requires an authenticated device session whose
/// <c>customer_id</c> matches the body and a live unlocked pairing for that registration.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class MobileSyncAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        IServiceProvider services = context.HttpContext.RequestServices;
        ISyncAuthorizationService authorization = services.GetRequiredService<ISyncAuthorizationService>();
        IAuthAuditService audit = services.GetRequiredService<IAuthAuditService>();
        IAuthContextAccessor authContext = services.GetRequiredService<IAuthContextAccessor>();
        TimeProvider timeProvider = services.GetRequiredService<TimeProvider>();

        Guid? bodyCustomerId = ParseCustomerId(GetCustomerId(context));
        ClaimsPrincipal user = context.HttpContext.User;

        SyncAuthorizationDecision decision = authorization.EvaluateMobileSync(
            user,
            bodyCustomerId,
            lastPulledAt: null);

        switch (decision.Status)
        {
            case SyncAuthorizationStatus.Allowed:
                if (!await IsDevicePairedAsync(context, user, timeProvider))
                {
                    await RecordDeniedAsync(
                        audit,
                        user,
                        authContext,
                        timeProvider,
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
                    authContext,
                    timeProvider,
                    bodyCustomerId,
                    "customer_mismatch",
                    context.HttpContext.RequestAborted);
                context.Result = new ForbidResult();
                return;
            default:
                await RecordDeniedAsync(
                    audit,
                    user,
                    authContext,
                    timeProvider,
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
        IAuthContextAccessor authContext,
        TimeProvider timeProvider,
        Guid? bodyCustomerId,
        string reason,
        CancellationToken cancellationToken)
    {
        string? claimCustomer = user.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        Guid? claimCustomerId = Guid.TryParse(claimCustomer, out Guid parsed) ? parsed : null;

        await audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.MobileSyncDenied,
                OccurredAt = timeProvider.GetUtcNow(),
                ProviderId = authContext.Provider?.ProviderId,
                CustomerId = bodyCustomerId ?? claimCustomerId,
                DeviceId = user.FindFirst(SecurityClaimTypes.DeviceId)?.Value,
                SessionId = user.FindFirst(SecurityClaimTypes.SessionId)?.Value,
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

    private static async Task<bool> IsDevicePairedAsync(
        ActionExecutingContext context,
        ClaimsPrincipal user,
        TimeProvider timeProvider)
    {
        string? regValue = user.FindFirst(SecurityClaimTypes.RegistrationId)?.Value;
        string? deviceValue = user.FindFirst(SecurityClaimTypes.DeviceId)?.Value;
        string? customerValue = user.FindFirst(SecurityClaimTypes.CustomerId)?.Value;
        if (!Guid.TryParse(regValue, out Guid regId) ||
            regId == Guid.Empty ||
            !Guid.TryParse(deviceValue, out Guid deviceId) ||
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

        DateTimeOffset now = timeProvider.GetUtcNow();
        return pairing is not null &&
               pairing.Id == regId &&
               pairing.PairedAt is not null &&
               !(pairing.IsLocked && (pairing.LockedUntil is null || pairing.LockedUntil > now));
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
