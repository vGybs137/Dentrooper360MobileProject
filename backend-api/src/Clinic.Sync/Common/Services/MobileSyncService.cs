using System.Security.Claims;
using Clinic.Application.Security;
using Clinic.Application.Security.Authentication;
using Clinic.Application.Security.Sessions;
using Clinic.Contracts.Common;
using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Contracts.Sync.Mobile.Push;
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
using FluentValidation.Results;
using Microsoft.Extensions.Logging;

namespace Clinic.Sync.Common.Services;

public sealed class MobileSyncService(
    IMobilePullSyncOrchestrator mobilePullOrchestrator,
    IMobilePushSyncOrchestrator mobilePushOrchestrator,
    ICorePushSyncUnitOfWork unitOfWork,
    IAuthContextAccessor authContext,
    IAuthOperatorRepository operators,
    TimeProvider timeProvider,
    ILogger<MobileSyncService> logger) : IMobileSyncService
{
    private readonly IMobilePullSyncOrchestrator _mobilePullOrchestrator = mobilePullOrchestrator;
    private readonly IMobilePushSyncOrchestrator _mobilePushOrchestrator = mobilePushOrchestrator;
    private readonly ICorePushSyncUnitOfWork _unitOfWork = unitOfWork;
    private readonly IAuthContextAccessor _authContext = authContext;
    private readonly IAuthOperatorRepository _operators = operators;
    private readonly TimeProvider _timeProvider = timeProvider;
    private readonly ILogger<MobileSyncService> _logger = logger;

    public async Task<ServiceResponse<MobilePullResponsePayload>> PullAsync(
        MobilePullRequestPayload request,
        IEnumerable<ValidationFailure> validationWarnings,
        ClaimsPrincipal? principal,
        CancellationToken cancellationToken)
    {
        try
        {
            Guid customerId = Guid.Parse(request.CustomerId!);
            (MobileSyncScope syncScope, int scopeVersion, string? providerId) = ResolveScope(
                customerId,
                principal);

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
            Guid customerId = Guid.Parse(request.CustomerId!);
            (_, _, string? providerId) = ResolveScope(customerId, principal);
            OperatorAuthContext operatorContext = RequireOperatorContext(customerId);
            AuthOperatorRecord operatorAccount = await RequireEligibleOperatorAsync(
                operatorContext,
                cancellationToken);

            var context = new MobilePushSyncContext
            {
                CustomerId = customerId,
                LastPulledSince = TimeHelper.FromLastPulledAt(request.LastPulledAt),
                Changes = request.Changes ?? [],
                ProviderId = providerId,
                OperatorId = operatorContext.OperatorId,
                OperatorCoreId = operatorAccount.CoreId,
                OperatorSessionId = operatorContext.SessionId,
                BranchId = null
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
        catch (MobilePushAuthorConflictException conflict)
        {
            return ServiceResponse.Fail<object?>(
                [new ResponseError
                {
                    Code = "MOBILE_SYNC_PENDING_AUTHOR_CONFLICT",
                    Message = conflict.Message
                }],
                409);
        }
        catch (MobilePushOperatorIneligibleException ineligible)
        {
            return ServiceResponse.Fail<object?>(
                [new ResponseError
                {
                    Code = "MOBILE_SYNC_OPERATOR_INELIGIBLE",
                    Message = ineligible.Message
                }],
                401);
        }
        catch (MobilePushMissingAttributionException missing)
        {
            return ServiceResponse.Fail<object?>(
                [new ResponseError
                {
                    Code = "MOBILE_SYNC_ATTRIBUTION_REQUIRED",
                    Message = missing.Message
                }],
                401);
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

    private (MobileSyncScope Scope, int Version, string? ProviderId) ResolveScope(
        Guid customerId,
        ClaimsPrincipal? principal)
    {
        _ = principal;

        // Phase 2: provider-specific record filtering remains deferred (FullClinic),
        // while authenticated provider context is attached for audit attribution.
        string? providerId = _authContext.Operator is { } provider && provider.CustomerId == customerId
            ? provider.ProviderId
            : null;

        return (MobileSyncScope.FullClinic, 1, providerId);
    }

    private OperatorAuthContext RequireOperatorContext(Guid customerId)
    {
        if (_authContext.Operator is not { } operatorContext ||
            operatorContext.CustomerId != customerId ||
            operatorContext.OperatorId == Guid.Empty ||
            operatorContext.SessionId == Guid.Empty)
        {
            throw new MobilePushMissingAttributionException();
        }

        return operatorContext;
    }

    private async Task<AuthOperatorRecord> RequireEligibleOperatorAsync(
        OperatorAuthContext operatorContext,
        CancellationToken cancellationToken)
    {
        AuthOperatorRecord? operatorAccount = await _operators.GetEligibilityByIdAsync(
            operatorContext.CustomerId,
            operatorContext.OperatorId,
            cancellationToken);

        DateTimeOffset now = _timeProvider.GetUtcNow();
        if (operatorAccount is null ||
            operatorAccount.IsProviderUnlinkedOrIneligible ||
            !string.Equals(operatorAccount.ProviderId, operatorContext.ProviderId, StringComparison.Ordinal) ||
            !operatorAccount.IsActive ||
            !operatorAccount.IsAccountEnabled ||
            operatorAccount.IsLocked ||
            (operatorAccount.LockedUntil is { } lockedUntil && lockedUntil > now) ||
            (operatorAccount.HasExpiry && (operatorAccount.ExpiresAt is null || operatorAccount.ExpiresAt <= now)) ||
            string.IsNullOrWhiteSpace(operatorAccount.CoreId))
        {
            throw new MobilePushOperatorIneligibleException();
        }

        return operatorAccount;
    }
}
