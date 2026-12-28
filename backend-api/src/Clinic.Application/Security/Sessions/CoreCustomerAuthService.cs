using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Security.Sessions;

public sealed class CoreCustomerAuthService(
    ICrmCustomerValidationClient crm,
    ISessionRefreshTokenService sessionRefresh,
    IAuthAuditService audit,
    TimeProvider timeProvider) : ICoreCustomerAuthService
{
    private readonly ICrmCustomerValidationClient _crm = crm;
    private readonly ISessionRefreshTokenService _sessionRefresh = sessionRefresh;
    private readonly IAuthAuditService _audit = audit;
    private readonly TimeProvider _timeProvider = timeProvider;

    public async Task<ServiceResponse<VerifyCustomerResponse>> VerifyAsync(
        VerifyCustomerRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = _timeProvider.GetUtcNow();

        if (!GuidValidator.BeValidNonEmptyGuid(request.CustomerId) ||
            string.IsNullOrWhiteSpace(request.ProductId) ||
            (request.InstallationId is not null && request.InstallationId.Trim().Length > 128))
        {
            await AuditFailedAsync(
                customerId: null,
                request.ProductId,
                AuthErrorCodes.CustomerInvalid,
                now,
                cancellationToken);

            return Fail(
                AuthErrorCodes.CustomerInvalid,
                "The customer is not valid for this product.",
                401);
        }

        Guid customerId = Guid.Parse(request.CustomerId!);
        string productId = request.ProductId.Trim();
        string? installationId = string.IsNullOrWhiteSpace(request.InstallationId)
            ? null
            : request.InstallationId.Trim();

        CrmCustomerValidationResult crmResult = await _crm.ValidateAsync(
            customerId.ToString("D"),
            productId,
            cancellationToken);

        if (crmResult.IsUnavailable)
        {
            await AuditFailedAsync(
                customerId,
                productId,
                AuthErrorCodes.CustomerValidationUnavailable,
                now,
                cancellationToken);

            return Fail(
                AuthErrorCodes.CustomerValidationUnavailable,
                "Customer validation is temporarily unavailable. Retry later.",
                503);
        }

        if (!crmResult.IsValid)
        {
            await AuditFailedAsync(
                customerId,
                productId,
                AuthErrorCodes.CustomerInvalid,
                now,
                cancellationToken);

            return Fail(
                AuthErrorCodes.CustomerInvalid,
                "The customer is not valid for this product.",
                403);
        }

        CoreSessionTokens session = await _sessionRefresh.IssueCoreSessionAsync(
            customerId,
            productId,
            installationId,
            cancellationToken);

        Dictionary<string, string> metadata = new()
        {
            ["product_id"] = productId
        };

        if (installationId is not null)
            metadata["installation_id"] = installationId;

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.CustomerVerifySucceeded,
                OccurredAt = now,
                CustomerId = customerId,
                SessionId = session.SessionId.ToString("D"),
                Succeeded = true,
                Metadata = metadata
            },
            cancellationToken);

        return ServiceResponse.Success(
            new VerifyCustomerResponse
            {
                AccessToken = session.AccessToken,
                RefreshToken = session.RefreshToken,
                ExpiresAt = session.ExpiresAt,
                CustomerId = session.CustomerId,
                ProductId = session.ProductId
            },
            200);
    }

    private Task AuditFailedAsync(
        Guid? customerId,
        string? productId,
        string failureReason,
        DateTimeOffset occurredAt,
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.CustomerVerifyFailed,
                OccurredAt = occurredAt,
                CustomerId = customerId,
                Succeeded = false,
                FailureReason = failureReason,
                Metadata = productId is null
                    ? null
                    : new Dictionary<string, string> { ["product_id"] = productId }
            },
            cancellationToken);

    private static ServiceResponse<VerifyCustomerResponse> Fail(string code, string message, int statusCode) =>
        ServiceResponse.Fail<VerifyCustomerResponse>(
            [new ResponseError { Code = code, Message = message }],
            statusCode);
}
