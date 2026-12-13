using Clinic.Contracts.Sync.Core.Push.Patients;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Push.Tables.Patients;

namespace Clinic.Sync.Core.Pull.Tables.Patients;

public sealed class CorePullPatientTableHandler(
    ICorePullSyncTableRepository<CorePushPatientPayload> repository)
    : CorePullSyncTableHandlerBase<CorePushPatientPayload>(repository)
{
    public override string TableName => SyncTableNames.Patients;
}
