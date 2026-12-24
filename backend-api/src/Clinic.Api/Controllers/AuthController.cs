using Clinic.Api.Security;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security.Pairing;
using Clinic.Application.Security.Sessions;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinic.Api.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    IAuthSessionService sessionService,
    IDevicePairingService pairingService,
    IClinicMembershipService clinicMembershipService,
    ICoreCustomerAuthService coreCustomerAuthService,
    IValidator<LoginRequest> loginValidator,
    IValidator<RefreshRequest> refreshValidator,
    IValidator<LogoutRequest> logoutValidator,
    IValidator<PairRequest> pairValidator,
    IValidator<RecoverRegistrationRequest> recoverRegistrationValidator,
    IValidator<SwitchClinicRequest> switchClinicValidator,
    IValidator<UnpairClinicRequest> unpairClinicValidator,
    IValidator<VerifyCustomerRequest> verifyCustomerValidator) : ControllerBase
{
    private readonly IAuthSessionService _sessionService = sessionService;
    private readonly IDevicePairingService _pairingService = pairingService;
    private readonly IClinicMembershipService _clinicMembershipService = clinicMembershipService;
    private readonly ICoreCustomerAuthService _coreCustomerAuthService = coreCustomerAuthService;
    private readonly IValidator<LoginRequest> _loginValidator = loginValidator;
    private readonly IValidator<RefreshRequest> _refreshValidator = refreshValidator;
    private readonly IValidator<LogoutRequest> _logoutValidator = logoutValidator;
    private readonly IValidator<PairRequest> _pairValidator = pairValidator;
    private readonly IValidator<RecoverRegistrationRequest> _recoverRegistrationValidator = recoverRegistrationValidator;
    private readonly IValidator<SwitchClinicRequest> _switchClinicValidator = switchClinicValidator;
    private readonly IValidator<UnpairClinicRequest> _unpairClinicValidator = unpairClinicValidator;
    private readonly IValidator<VerifyCustomerRequest> _verifyCustomerValidator = verifyCustomerValidator;

    [AllowAnonymous]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [CrmApiKeyAuthorize]
    [HttpGet("verify-customer")]
    public Task<ActionResult<ApiResponse<VerifyCustomerResponse>>> VerifyCustomer(
        [FromQuery] string? customerId,
        [FromQuery] string? productId,
        [FromQuery] string? installationId,
        CancellationToken cancellationToken)
    {
        VerifyCustomerRequest request = new()
        {
            CustomerId = customerId,
            ProductId = productId,
            InstallationId = installationId
        };

        return ExecuteAsync(
            request,
            _verifyCustomerValidator,
            (payload, token) => _coreCustomerAuthService.VerifyAsync(payload, token),
            cancellationToken);
    }

    [Authorize(Policy = AuthPolicies.DeviceSession)]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthUserResponse>>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        ActionResult<ApiResponse<AuthUserResponse>> result = await ExecuteAsync(
            request,
            _loginValidator,
            (payload, token) => _sessionService.LoginAsync(User, payload, token),
            cancellationToken,
            onSuccess: user =>
            {
                if (!string.IsNullOrWhiteSpace(user?.ProviderSessionToken))
                    Response.Headers[AuthHeaders.ProviderSession] = user.ProviderSessionToken;
            });

        return result;
    }

    [AllowAnonymous]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [HttpPost("refresh")]
    public Task<ActionResult<ApiResponse<RefreshResponse>>> Refresh(
        [FromBody] RefreshRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _refreshValidator,
            (payload, token) => _sessionService.RefreshAsync(payload, token),
            cancellationToken);
    }

    [AllowAnonymous]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [HttpPost("logout")]
    public async Task<ActionResult<ApiResponse<object?>>> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        string? providerSessionCredential = Request.Headers[AuthHeaders.ProviderSession].FirstOrDefault();

        if (!string.IsNullOrWhiteSpace(providerSessionCredential) &&
            string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            ServiceResponse<object?> response = await _sessionService.LogoutAsync(
                request,
                cancellationToken,
                providerSessionCredential);
            return ToActionResult(response);
        }

        return await ExecuteAsync(
            request,
            _logoutValidator,
            (payload, token) => _sessionService.LogoutAsync(payload, token, providerSessionCredential),
            cancellationToken);
    }

    [AllowAnonymous]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [HttpPost("pair")]
    public Task<ActionResult<ApiResponse<PairResponse>>> Pair(
        [FromBody] PairRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _pairValidator,
            (payload, token) => _pairingService.PairAsync(payload, token),
            cancellationToken);
    }

    [AllowAnonymous]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [HttpPost("recover-registration")]
    public Task<ActionResult<ApiResponse<RecoverRegistrationResponse>>> RecoverRegistration(
        [FromBody] RecoverRegistrationRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _recoverRegistrationValidator,
            (payload, token) => _pairingService.RecoverAsync(payload, token),
            cancellationToken);
    }

    [Authorize(Policy = AuthPolicies.ProviderSession)]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<AuthUserResponse>>> Me(CancellationToken cancellationToken)
    {
        ServiceResponse<AuthUserResponse> response =
            await _sessionService.GetCurrentUserAsync(User, cancellationToken);
        return ToActionResult(response);
    }

    [Authorize(Policy = AuthPolicies.DeviceSession)]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [HttpGet("clinics")]
    public async Task<ActionResult<ApiResponse<ClinicsResponse>>> Clinics(
        [FromQuery(Name = "device_id")] string? deviceId,
        CancellationToken cancellationToken)
    {
        ServiceResponse<ClinicsResponse> response =
            await _clinicMembershipService.ListClinicsAsync(User, deviceId, cancellationToken);
        return ToActionResult(response);
    }

    [Authorize(Policy = AuthPolicies.DeviceSession)]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [HttpPost("switch-clinic")]
    public Task<ActionResult<ApiResponse<SwitchClinicResponse>>> SwitchClinic(
        [FromBody] SwitchClinicRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _switchClinicValidator,
            (payload, token) => _clinicMembershipService.SwitchClinicAsync(User, payload, token),
            cancellationToken);
    }

    [Authorize(Policy = AuthPolicies.DeviceSession)]
    [EnableRateLimiting(ClientRateLimitKey.AuthPolicy)]
    [HttpPost("unpair-clinic")]
    public Task<ActionResult<ApiResponse<object?>>> UnpairClinic(
        [FromBody] UnpairClinicRequest request,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(
            request,
            _unpairClinicValidator,
            (payload, token) => _clinicMembershipService.UnpairClinicAsync(User, payload, token),
            cancellationToken);
    }

    private async Task<ActionResult<ApiResponse<TResponse>>> ExecuteAsync<TRequest, TResponse>(
        TRequest request,
        IValidator<TRequest> validator,
        Func<TRequest, CancellationToken, Task<ServiceResponse<TResponse>>> action,
        CancellationToken cancellationToken,
        Action<TResponse>? onSuccess = null)
    {
        ValidationResult validatorResult = await validator.ValidateAsync(request, cancellationToken);
        List<ValidationFailure> errors = [.. validatorResult.Errors.Where(error => error.Severity == Severity.Error)];

        if (errors.Count != 0)
        {
            return StatusCode(
                StatusCodes.Status422UnprocessableEntity,
                ApiResponse.Fail<TResponse>(errors.ConvertAll(error => new ResponseError
                {
                    Code = error.ErrorCode,
                    Message = error.ErrorMessage
                })));
        }

        ServiceResponse<TResponse> response = await action(request, cancellationToken);
        if (response is { Success: true, Data: not null })
            onSuccess?.Invoke(response.Data);

        return ToActionResult(response);
    }

    private ActionResult<ApiResponse<TResponse>> ToActionResult<TResponse>(ServiceResponse<TResponse> response)
    {
        if (!response.Success)
        {
            return StatusCode(
                response.StatusCode,
                ApiResponse.Fail<TResponse>(response.Errors!));
        }

        if (response.StatusCode == StatusCodes.Status204NoContent)
            return NoContent();

        return StatusCode(response.StatusCode, ApiResponse.Success(response.Data));
    }
}
