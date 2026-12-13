using Clinic.Contracts.Sync.Core.Push.Appointments;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Push.Tables.Appointments;

namespace Clinic.Sync.Core.Pull.Tables.Appointments;

public sealed class CorePullAppointmentTableHandler(
    ICorePullSyncTableRepository<CorePushAppointmentPayload> repository)
    : CorePullSyncTableHandlerBase<CorePushAppointmentPayload>(repository)
{
    public override string TableName => SyncTableNames.Appointments;
}
