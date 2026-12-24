using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authorization;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Clinic.Contracts.Sync.Core.Ack;
using Clinic.Contracts.Sync.Core.FirstSync;
using Clinic.Contracts.Sync.Core.PersonPhotos;
using Clinic.Contracts.Sync.Core.Pull;
using Clinic.Contracts.Sync.Core.Push;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Clinic.Api.Security;

/// <summary>
/// Gates core (desktop) Watermelon sync via a CRM-issued core JWT whose
/// <c>customer_id</c> matches the request body.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class CoreSyncAuthorizeAttribute : Attribute, IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        ISyncAuthorizationService authorization =
            context.HttpContext.RequestServices.GetRequiredService<ISyncAuthorizationService>();
        IAuthAuditService audit =
            context.HttpContext.RequestServices.GetRequiredService<IAuthAuditService>();
        TimeProvider timeProvider =
            context.HttpContext.RequestServices.GetRequiredService<TimeProvider>();

        Guid? bodyCustomerId = ParseCustomerId(GetCustomerId(context));
        ClaimsPrincipal user = context.HttpContext.User;

        SyncAuthorizationDecision decision = authorization.EvaluateCoreSync(user, bodyCustomerId);
        switch (decision.Status)
        {
            case SyncAuthorizationStatus.Allowed:
                await next();
                return;
            case SyncAuthorizationStatus.Forbidden:
                await RecordDeniedAsync(
                    audit,
                    user,
                    timeProvider,
                    bodyCustomerId,
                    "customer_mismatch",
                    context.HttpContext.RequestAborted);
                context.Result = ErrorResult(
                    StatusCodes.Status403Forbidden,
                    AuthErrorCodes.CustomerMismatch,
                    "The requested customer_id does not match the authenticated Core session.");
                return;
            default:
                await RecordDeniedAsync(
                    audit,
                    user,
                    timeProvider,
                    bodyCustomerId,
                    "unauthenticated",
                    context.HttpContext.RequestAborted);
                context.Result = ErrorResult(
                    StatusCodes.Status401Unauthorized,
                    AuthErrorCodes.AuthenticationRequired,
                    "A valid Core session is required.");
                return;
        }
    }

    private static ObjectResult ErrorResult(int statusCode, string code, string message) =>
        new(ApiResponse.Fail<object?>([new ResponseError { Code = code, Message = message }]))
        {
            StatusCode = statusCode
        };

    private static async Task RecordDeniedAsync(
        IAuthAuditService audit,
        ClaimsPrincipal user,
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
                EventType = AuthAuditEventType.CoreSyncDenied,
                OccurredAt = timeProvider.GetUtcNow(),
                CustomerId = bodyCustomerId ?? claimCustomerId,
                SessionId = user.FindFirst(SecurityClaimTypes.SessionId)?.Value,
                Succeeded = false,
                FailureReason = reason,
                Metadata = new Dictionary<string, string>
                {
                    ["claim_customer_id"] = claimCustomer ?? string.Empty,
                    ["body_customer_id"] = bodyCustomerId?.ToString() ?? string.Empty,
                    ["product_id"] = user.FindFirst(SecurityClaimTypes.ProductId)?.Value ?? string.Empty
                }
            },
            cancellationToken);
    }

    private static string? GetCustomerId(ActionExecutingContext context) =>
        GetPayload(context) switch
        {
            CorePushRequestPayload push => push.CustomerId,
            CoreFirstSyncRequestPayload firstSync => firstSync.CustomerId,
            CorePullRequestPayload pull => pull.CustomerId,
            CoreAckRequestPayload ack => ack.CustomerId,
            PersonPhotoBatchPayload photos => photos.CustomerId,
            _ => null
        };

    private static object? GetPayload(ActionExecutingContext context) =>
        context.ActionArguments.Values.FirstOrDefault(argument =>
            argument is CorePushRequestPayload
                or CoreFirstSyncRequestPayload
                or CorePullRequestPayload
                or CoreAckRequestPayload
                or PersonPhotoBatchPayload);

    private static Guid? ParseCustomerId(string? customerId) =>
        Guid.TryParse(customerId, out Guid parsed) ? parsed : null;
}
