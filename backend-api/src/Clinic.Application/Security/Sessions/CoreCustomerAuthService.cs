using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Tokens;
using Clinic.Application.Security.Audit;
using Clinic.Application.Security.Sessions;
using Clinic.Application.Validation;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;

namespace Clinic.Application.Security.Sessions;

public sealed class CoreCustomerAuthService(
    ICrmCustomerValidationClient crm,
    IJwtTokenService jwtTokens,
    ISessionRefreshTokenService sessionRefresh,
    IAuthAuditService audit) : ICoreCustomerAuthService
{
    private readonly ICrmCustomerValidationClient _crm = crm;
    private readonly IJwtTokenService _jwtTokens = jwtTokens;
    private readonly ISessionRefreshTokenService _sessionRefresh = sessionRefresh;
    private readonly IAuthAuditService _audit = audit;

    public async Task<ServiceResponse<VerifyCustomerResponse>> VerifyAsync(
        VerifyCustomerRequest request,
        CancellationToken cancellationToken)
    {
        DateTimeOffset now = DateTimeOffset.UtcNow;

        if (!GuidValidator.BeValidNonEmptyGuid(request.CustomerId) ||
            string.IsNullOrWhiteSpace(request.ProductId))
        {
            await AuditFailedAsync(
                customerId: null,
                request.ProductId,
                AuthErrorCodes.CustomerInvalid,
                cancellationToken);

            return Fail(
                AuthErrorCodes.CustomerInvalid,
                "The customer is not valid for this product.",
                401);
        }

        Guid customerId = Guid.Parse(request.CustomerId!);
        string productId = request.ProductId.Trim();

        CrmCustomerValidationResult crmResult = await _crm.ValidateAsync(
            customerId.ToString("D"),
            productId,
            cancellationToken);

        if (!crmResult.IsValid)
        {
            await AuditFailedAsync(
                customerId,
                productId,
                AuthErrorCodes.CustomerInvalid,
                cancellationToken);

            return Fail(
                AuthErrorCodes.CustomerInvalid,
                "The customer is not valid for this product.",
                403);
        }

        CoreSessionTokens session = _jwtTokens.GenerateCoreSession(customerId, productId, now);
        await IssuedSessionRefreshRecorder.RecordAsync(
            _jwtTokens,
            _sessionRefresh,
            session.RefreshToken,
            now,
            cancellationToken);

        await _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.CustomerVerifySucceeded,
                OccurredAt = now,
                CustomerId = customerId,
                SessionId = session.SessionId.ToString(),
                Succeeded = true,
                Metadata = new Dictionary<string, string>
                {
                    ["product_id"] = productId
                }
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
        CancellationToken cancellationToken) =>
        _audit.RecordAsync(
            new AuthAuditEvent
            {
                EventType = AuthAuditEventType.CustomerVerifyFailed,
                OccurredAt = DateTimeOffset.UtcNow,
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
