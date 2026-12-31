using Dentrooper360SyncService.Worker.Clinic.Contracts.Ack;
using Dentrooper360SyncService.Worker.Sync.Common.Tables;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Abstraction;
using Dentrooper360SyncService.Worker.Sync.Core.Pull.Context;

namespace Dentrooper360SyncService.Worker.Sync.Core.Pull.Tables.Appointments;

public sealed class CorePullAppointmentTableHandler(
    ICorePullAppointmentApplicator applicator,
    ILogger<CorePullAppointmentTableHandler> logger) : ICorePullTableHandler
{
    public string TableName => SyncTableNames.Appointments;

    public async Task ProcessAsync(CorePullSyncContext context, CancellationToken cancellationToken)
    {
        if (!context.Batch.Changes.TryGetValue(TableName, out var changes))
        {
            return;
        }

        var preparation = CorePullAppointmentBatch.Prepare(changes);

        foreach (var rejection in preparation.Rejections)
        {
            context.Errors.Add(new CoreAckIssue
            {
                OperationId = rejection.OperationId,
                Table = TableName,
                MobileId = rejection.MobileId,
                CoreId = rejection.CoreId,
                Code = rejection.Code,
                Message = rejection.Message,
            });
        }

        foreach (var row in preparation.Rows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            CorePullAppointmentApplyResult result;

            try
            {
                result = await applicator.ApplyAsync(context.CustomerId, row, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception exception)
            {
                logger.LogError(
                    exception,
                    "SP_ApplyAppointmentSync failed for appointment {MobileId}.",
                    row.MobileId);

                context.Errors.Add(Issue(
                    row.OperationId,
                    row.MobileId,
                    row.CoreId,
                    "APPLY_FAILED",
                    exception.Message));

                continue;
            }

            Record(context, row, result);
        }
    }

    private static void Record(
        CorePullSyncContext context,
        CorePullAppointmentRow row,
        CorePullAppointmentApplyResult result)
    {
        if (!result.Succeeded)
        {
            var issue = Issue(
                row.OperationId,
                result.MobileId,
                result.CoreId ?? row.CoreId,
                result.ErrorCode ?? "APPLY_FAILED",
                result.ErrorMessage ?? "SP_ApplyAppointmentSync failed.");

            if (string.Equals(result.ErrorCode, "CONFLICT", StringComparison.Ordinal))
            {
                context.Conflicts.Add(issue);
            }
            else
            {
                context.Errors.Add(issue);
            }

            return;
        }

        switch (row.Operation)
        {
            case CorePullAppointmentBatch.Create:
                context.CreatedCount++;
                context.Created.Add(new CoreAckCreatedIdentity
                {
                    OperationId = row.OperationId,
                    Table = SyncTableNames.Appointments,
                    MobileId = result.MobileId,
                    CoreId = result.CoreId ?? row.CoreId ?? result.MobileId,
                });
                break;
            case CorePullAppointmentBatch.Update:
                context.UpdatedCount++;
                break;
            case CorePullAppointmentBatch.Delete:
                context.DeletedCount++;
                break;
        }
    }

    private static CoreAckIssue Issue(
        string? operationId,
        string? mobileId,
        string? coreId,
        string code,
        string message) =>
        new()
        {
            OperationId = operationId,
            Table = SyncTableNames.Appointments,
            MobileId = mobileId,
            CoreId = coreId,
            Code = code,
            Message = message,
        };
}
