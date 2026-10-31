using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.Pull.Abstraction;

namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Appointments;

public sealed class CorePullAppointmentTableHandler(
    ISyncChangeApplicator applicator,
    ILogger<CorePullAppointmentTableHandler> logger)
    : CorePullRowTableHandlerBase(applicator, logger)
{
    public override string TableName => SyncTableNames.Appointments;
}
