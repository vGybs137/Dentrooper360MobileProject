using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Records;

namespace Clinic.Sync.Mobile.Pull.Tables.Patients;

public sealed class MobilePullPatientTableHandler(
    IMobilePullSyncTableRepository<MobilePullPatientRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullPatientRecord>(repository)
{
    public override string TableName => SyncTableNames.Patients;
}
