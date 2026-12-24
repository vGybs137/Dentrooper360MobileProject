using Clinic.Contracts.Sync.Mobile.Photos;
using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Contracts.Sync.Core.PersonPhotos;
using Clinic.Contracts.Sync.Core.FirstSync;
using Clinic.Contracts.Sync.Core.Ack;
using Clinic.Contracts.Sync.Core.Pull;
using Clinic.Contracts.Sync.Core.Push;
using Clinic.Api.Security;
using Clinic.Contracts.Common;
using Clinic.Sync.Common;
using Clinic.Sync.Common.Services;
using Clinic.Infrastructure.Repositories.Sync.Core.PersonPhotos;
using Clinic.Infrastructure.Repositories.Sync.Mobile.Photos;
using Clinic.Sync.Core.Pull.Records;
using Clinic.Sync.Core.Push.Records;
using Clinic.Sync.Mobile.Photos;
using Clinic.Sync.Mobile.Push.Records;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Clinic.Api.Controllers;

[ApiController]
[Authorize(Policy = AuthPolicies.AuthenticatedSession)]
[EnableRateLimiting(ClientRateLimitKey.SyncPolicy)]
[Route("api/[controller]")]
public sealed class SyncController(
    IValidator<CorePushRequestPayload> corePushValidator,
    IValidator<CoreFirstSyncRequestPayload> coreFirstSyncValidator,
    IValidator<CorePullRequestPayload> corePullValidator,
    IValidator<CoreAckRequestPayload> coreAckValidator,
    IValidator<MobilePullRequestPayload> mobilePullValidator,
    IValidator<MobilePushRequestPayload> mobilePushValidator,
    IValidator<MobilePatientPhotoRequestPayload> patientPhotoValidator,
    ICoreSyncService coreSyncService,
    IMobileSyncService mobileSyncService,
    PersonPhotoBatchRepository personPhotos,
    MobilePatientPhotoRepository patientPhotos,
    ILogger<SyncController> logger) : ControllerBase
{
    private readonly IValidator<CorePushRequestPayload> _corePushValidator = corePushValidator;
    private readonly IValidator<CoreFirstSyncRequestPayload> _coreFirstSyncValidator = coreFirstSyncValidator;
    private readonly IValidator<CorePullRequestPayload> _corePullValidator = corePullValidator;
    private readonly IValidator<CoreAckRequestPayload> _coreAckValidator = coreAckValidator;
    private readonly IValidator<MobilePullRequestPayload> _mobilePullValidator = mobilePullValidator;
    private readonly IValidator<MobilePushRequestPayload> _mobilePushValidator = mobilePushValidator;
    private readonly IValidator<MobilePatientPhotoRequestPayload> _patientPhotoValidator = patientPhotoValidator;
    private readonly ICoreSyncService _coreSyncService = coreSyncService;
    private readonly IMobileSyncService _mobileSyncService = mobileSyncService;
    private readonly PersonPhotoBatchRepository _personPhotos = personPhotos;
    private readonly MobilePatientPhotoRepository _patientPhotos = patientPhotos;

    [Authorize(Policy = AuthPolicies.AuthenticatedSession)]
    [HttpGet]
    public IActionResult Get()
    {
        return Ok();
    }

    [Authorize(Policy = AuthPolicies.CoreSession)]
    [CoreSyncAuthorize]
    [HttpPost("core/push")]
    public async Task<ActionResult<ApiResponse<CorePushResponsePayload>>> CorePush(
        [FromBody] CorePushRequestPayload request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            request,
            _corePushValidator,
            (payload, warnings, token) => _coreSyncService.PushAsync(payload, warnings, token),
            cancellationToken);
    }

    [Authorize(Policy = AuthPolicies.CoreSession)]
    [CoreSyncAuthorize]
    [HttpPost("core/first-sync")]
    public async Task<ActionResult<ApiResponse<CoreFirstSyncResponsePayload>>> CoreFirstSync(
        [FromBody] CoreFirstSyncRequestPayload request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            request,
            _coreFirstSyncValidator,
            (payload, warnings, token) => _coreSyncService.FirstSyncAsync(payload, warnings, token),
            cancellationToken);
    }

    [Authorize(Policy = AuthPolicies.CoreSession)]
    [CoreSyncAuthorize]
    [HttpPost("core/person-photos")]
    public async Task<ActionResult<ApiResponse<PersonPhotoBatchResponsePayload>>> PersonPhotos(
        [FromBody] PersonPhotoBatchPayload request,
        CancellationToken cancellationToken)
    {
        try
        {
            PersonPhotoBatchResponsePayload result = await _personPhotos.ApplyAsync(request, cancellationToken);
            return Ok(ApiResponse.Success(result));
        }
        catch (PersonPhotoBatchException exception)
        {
            return StatusCode(
                exception.StatusCode,
                ApiResponse.Fail<PersonPhotoBatchResponsePayload>(
                [
                    new ResponseError
                    {
                        Code = "PERSON_PHOTO_BATCH_INVALID",
                        Message = exception.Message,
                    }
                ]));
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Person photo batch failed.");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse.Fail<PersonPhotoBatchResponsePayload>(
                [
                    new ResponseError
                    {
                        Code = "PERSON_PHOTO_BATCH_FAILED",
                        Message = SyncClientError.Message,
                    }
                ]));
        }
    }

    [Authorize(Policy = AuthPolicies.CoreSession)]
    [CoreSyncAuthorize]
    [HttpPost("core/pull")]
    public async Task<ActionResult<ApiResponse<CorePullResponsePayload>>> CorePull(
        [FromBody] CorePullRequestPayload request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            request,
            _corePullValidator,
            (payload, warnings, token) => _coreSyncService.PullAsync(payload, warnings, token),
            cancellationToken);
    }

    [Authorize(Policy = AuthPolicies.CoreSession)]
    [CoreSyncAuthorize]
    [HttpPost("core/ack")]
    public async Task<ActionResult<ApiResponse<CoreAckResponsePayload>>> CoreAck(
        [FromBody] CoreAckRequestPayload request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            request,
            _coreAckValidator,
            (payload, warnings, token) => _coreSyncService.AckAsync(payload, warnings, token),
            cancellationToken);
    }

    [Authorize(Policy = AuthPolicies.ProviderSession)]
    [MobileSyncAuthorize]
    [HttpPost("mobile/pull")]
    public async Task<ActionResult<ApiResponse<MobilePullResponsePayload>>> MobilePull(
        [FromBody] MobilePullRequestPayload request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            request,
            _mobilePullValidator,
            (payload, warnings, token) => _mobileSyncService.PullAsync(payload, warnings, User, token),
            cancellationToken);
    }

    [Authorize(Policy = AuthPolicies.ProviderSession)]
    [MobileSyncAuthorize]
    [HttpPost("mobile/patient-photos")]
    public async Task<ActionResult<ApiResponse<MobilePatientPhotoResponsePayload>>> PatientPhotos(
        [FromBody] MobilePatientPhotoRequestPayload request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            request,
            _patientPhotoValidator,
            (payload, _, token) => _patientPhotos.ListAsync(payload, token),
            cancellationToken);
    }

    [Authorize(Policy = AuthPolicies.ProviderSession)]
    [MobileSyncAuthorize]
    [HttpPost("mobile/push")]
    public async Task<ActionResult<ApiResponse<object?>>> MobilePush(
        [FromBody] MobilePushRequestPayload request,
        CancellationToken cancellationToken)
    {
        return await ExecuteAsync(
            request,
            _mobilePushValidator,
            (payload, warnings, token) => _mobileSyncService.PushAsync(payload, warnings, User, token),
            cancellationToken);
    }

    private async Task<ActionResult<ApiResponse<TResponse>>> ExecuteAsync<TRequest, TResponse>(
        TRequest request,
        IValidator<TRequest> validator,
        Func<TRequest, IEnumerable<ValidationFailure>, CancellationToken, Task<ServiceResponse<TResponse>>> action,
        CancellationToken cancellationToken)
    {
        var validatorResult = await validator.ValidateAsync(request, cancellationToken);

        List<ValidationFailure> errors = [.. validatorResult.Errors.Where(error => error.Severity == Severity.Error)];
        List<ValidationFailure> warnings = [.. validatorResult.Errors.Where(error => error.Severity == Severity.Warning)];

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

        ServiceResponse<TResponse> response;
        try
        {
            response = await action(request, warnings, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            logger.LogError(exception, "Sync request failed.");
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                ApiResponse.Fail<TResponse>(
                [
                    new ResponseError
                    {
                        Code = "SYNC_FAILED",
                        Message = SyncClientError.Message,
                    }
                ]));
        }

        if (!response.Success)
        {
            return StatusCode(
                response.StatusCode,
                ApiResponse.Fail<TResponse>(response.Errors!));
        }

        return Ok(ApiResponse.Success(response.Data));
    }
}
