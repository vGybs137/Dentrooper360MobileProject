using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Contracts.Sync.Mobile.Pull;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Clinic.Application.Security.Clinics;
using Clinic.Application.Security;
using Clinic.Contracts.Auth;
using Clinic.Contracts.Common;
using Clinic.Domain.Enums;
using Clinic.Sync.Common;
using Clinic.Sync.Common.Helpers;
using Clinic.Sync.Core.Push.Abstraction;
using Clinic.Sync.Mobile.Pull.Context;
using Clinic.Sync.Mobile.Pull.Helpers;
using Clinic.Sync.Mobile.Pull.Orchestration;
using Clinic.Sync.Mobile.Push;
using Clinic.Sync.Mobile.Push.Context;
using Clinic.Sync.Mobile.Push.Orchestration;
using Clinic.Sync.Mobile.Push.Records;
using FluentValidation.Results;
using Microsoft.Extensions.Logging;

namespace Clinic.Sync.Common.Services;

public sealed class MobileSyncService(
    IMobilePullSyncOrchestrator mobilePullOrchestrator,
    IMobilePushSyncOrchestrator mobilePushOrchestrator,
    ICorePushSyncUnitOfWork unitOfWork,
    IProviderClinicMembershipRepository memberships,
    ILogger<MobileSyncService> logger) : IMobileSyncService
{
    private readonly IMobilePullSyncOrchestrator _mobilePullOrchestrator = mobilePullOrchestrator;
    private readonly IMobilePushSyncOrchestrator _mobilePushOrchestrator = mobilePushOrchestrator;
    private readonly ICorePushSyncUnitOfWork _unitOfWork = unitOfWork;
    private readonly IProviderClinicMembershipRepository _memberships = memberships;
    private readonly ILogger<MobileSyncService> _logger = logger;

    public async Task<ServiceResponse<MobilePullResponsePayload>> PullAsync(
        MobilePullRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        ClaimsPrincipal? principal,
        CancellationToken cancellationToken)
    {
        try
        {
            var customerId = Guid.Parse(request.CustomerId!);
            (MobileSyncScope syncScope, int scopeVersion, string? providerId) = await ResolveScopeAsync(
                customerId,
                principal,
                cancellationToken);

            var context = new MobilePullSyncContext
            {
                CustomerId = customerId,
                LastPulledSince = TimeHelper.FromLastPulledAt(request.LastPulledAt),
                SchemaVersion = request.SchemaVersion,
                Migration = MobilePullMigrationResolver.Resolve(request.Migration, request.SchemaVersion),
                SyncScope = syncScope,
                ScopeVersion = scopeVersion,
                ProviderId = providerId,
                PageSize = request.Limit,
                PatientAfterId = Guid.TryParse(request.PatientAfterId, out Guid afterPatientId) ? afterPatientId : null,
                IncludeProfilePhotos = request.IncludeProfilePhotos ?? true
            };

            await _unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    context.SnapshotTimestamp = DateTimeOffset.UtcNow;
                    await _mobilePullOrchestrator.HandleAsync(context, ct);
                },
                cancellationToken);

            var response = new MobilePullResponsePayload
            {
                Timestamp = TimeHelper.ToUnixMilliseconds(context.SnapshotTimestamp),
                Changes = context.Changes,
                AppliedSyncScope = MobileSyncScopeMapper.ToContract(context.SyncScope),
                ScopeVersion = context.ScopeVersion,
                HasMore = context.HasMore,
                NextPatientId = context.NextPatientId
            };

            return ServiceResponse.Success(response, 200);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Mobile pull failed for customer {CustomerId}.", request.CustomerId);
            return ServiceResponse.Fail<MobilePullResponsePayload>(
                [new ResponseError { Code = "MOBILE_SYNC_PULL_FAILED", Message = SyncClientError.Message }],
                500);
        }
    }

    public async Task<ServiceResponse<object?>> PushAsync(
        MobilePushRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        ClaimsPrincipal? principal,
        CancellationToken cancellationToken)
    {
        try
        {
            var customerId = Guid.Parse(request.CustomerId!);
            // Resolve scope from the JWT principal so push stays tenant/session-bound
            // the same way pull does (authorize already enforced customer_id match).
            (_, _, string? providerId) = await ResolveScopeAsync(
                customerId,
                principal,
                cancellationToken);

            var context = new MobilePushSyncContext
            {
                CustomerId = customerId,
                LastPulledSince = TimeHelper.FromLastPulledAt(request.LastPulledAt),
                Changes = request.Changes ?? [],
                ProviderId = providerId
            };

            await _unitOfWork.ExecuteInTransactionAsync(
                async ct =>
                {
                    context.SyncTimestamp = DateTimeOffset.UtcNow;
                    context.LastModifiedCursor = context.SyncTimestamp;
                    await _mobilePushOrchestrator.HandleAsync(context, ct);
                },
                cancellationToken);

            return ServiceResponse.Success<object?>(null, 200);
        }
        catch (MobilePushConflictException conflict)
        {
            return ServiceResponse.Fail<object?>(
                [new ResponseError
                {
                    Code = "MOBILE_SYNC_PUSH_CONFLICT",
                    Message = conflict.Message
                }],
                409);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Mobile push failed for customer {CustomerId}.", request.CustomerId);
            return ServiceResponse.Fail<object?>(
                [new ResponseError { Code = "MOBILE_SYNC_PUSH_FAILED", Message = SyncClientError.Message }],
                500);
        }
    }

    private async Task<(MobileSyncScope Scope, int Version, string? ProviderId)> ResolveScopeAsync(
        Guid customerId,
        ClaimsPrincipal? principal,
        CancellationToken cancellationToken)
    {
        if (string.Equals(
                principal?.FindFirst(SecurityClaimTypes.TokenKind)?.Value,
                AuthTokenKinds.Device,
                StringComparison.Ordinal))
        {
            return (MobileSyncScope.FullClinic, 1, null);
        }

        string? providerId = principal?.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
            ?? principal?.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(providerId))
            return (MobileSyncScope.FullClinic, 1, null);

        ProviderClinicMembershipRecord? membership = await _memberships.GetForProviderAsync(
            customerId,
            providerId,
            cancellationToken);

        if (membership is null)
            return (MobileSyncScope.FullClinic, 1, providerId);

        return (
            membership.SyncScope,
            membership.ScopeVersion > 0 ? membership.ScopeVersion : 1,
            providerId);
    }
}
