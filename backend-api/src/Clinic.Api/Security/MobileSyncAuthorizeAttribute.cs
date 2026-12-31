using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authorization;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Clinic.Contracts.Sync.Mobile.Photos;
using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Contracts.Sync.Mobile.Push;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinic.Api.Security;

/// <summary>
/// Gates clinical mobile endpoints (pull, push, patient-photos). Requires both an authenticated
/// device session and an active bound provider session whose <c>customer_id</c> matches the body,
/// plus a live unlocked pairing for that registration.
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

        if (decision.Status == SyncAuthorizationStatus.Unauthorized || authContext.Device is null)
        {
            await RecordDeniedAsync(
                audit,
                user,
                authContext,
                timeProvider,
                bodyCustomerId,
                "unauthenticated",
                context.HttpContext.RequestAborted);
            context.Result = ErrorResult(
                StatusCodes.Status401Unauthorized,
                AuthErrorCodes.AuthenticationRequired,
                "A valid device session is required.");
            return;
        }

        if (authContext.Operator is null || authContext.Operator.OperatorId == Guid.Empty)
        {
            await RecordDeniedAsync(
                audit,
                user,
                authContext,
                timeProvider,
                bodyCustomerId,
                authContext.Operator is null ? "provider_session_required" : "operator_identity_missing",
                context.HttpContext.RequestAborted);
            context.Result = ErrorResult(
                StatusCodes.Status401Unauthorized,
                authContext.Operator is null
                    ? AuthErrorCodes.ProviderSessionRequired
                    : AuthErrorCodes.ProviderSessionInvalid,
                authContext.Operator is null
                    ? "A valid provider session is required."
                    : "The provider session is invalid.");
            return;
        }

        if (authContext.Operator.CustomerId != authContext.Device.CustomerId ||
            authContext.Operator.RegistrationId != authContext.Device.RegistrationId ||
            authContext.Operator.DeviceId != authContext.Device.DeviceId)
        {
            await RecordDeniedAsync(
                audit,
                user,
                authContext,
                timeProvider,
                bodyCustomerId,
                "provider_session_mismatch",
                context.HttpContext.RequestAborted);
            context.Result = ErrorResult(
                StatusCodes.Status401Unauthorized,
                AuthErrorCodes.ProviderSessionMismatch,
                "The provider session does not match the active device registration.");
            return;
        }

        if (decision.Status == SyncAuthorizationStatus.Forbidden)
        {
            await RecordDeniedAsync(
                audit,
                user,
                authContext,
                timeProvider,
                bodyCustomerId,
                "customer_mismatch",
                context.HttpContext.RequestAborted);
            context.Result = ErrorResult(
                StatusCodes.Status403Forbidden,
                AuthErrorCodes.CustomerMismatch,
                "The requested customer_id does not match the authenticated session.");
            return;
        }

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
            context.Result = ErrorResult(
                StatusCodes.Status403Forbidden,
                AuthErrorCodes.DeviceNotPaired,
                "The device is not paired to this clinic.");
            return;
        }

        await next();
    }

    private static ObjectResult ErrorResult(int statusCode, string code, string message) =>
        new(ApiResponse.Fail<object?>([new ResponseError { Code = code, Message = message }]))
        {
            StatusCode = statusCode
        };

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
                OperatorId = authContext.Operator?.OperatorId,
                ProviderId = authContext.Operator?.ProviderId,
                CustomerId = bodyCustomerId ?? claimCustomerId,
                DeviceId = user.FindFirst(SecurityClaimTypes.DeviceId)?.Value,
                SessionId = (authContext.Operator?.SessionId ?? authContext.Device?.SessionId)?.ToString("D")
                    ?? user.FindFirst(SecurityClaimTypes.SessionId)?.Value,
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
