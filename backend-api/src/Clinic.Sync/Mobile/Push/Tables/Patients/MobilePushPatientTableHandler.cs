using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Tables.Patients;

public sealed class MobilePushPatientTableHandler(
    IMobilePushSyncTableRepository<MobilePushPatientRecord> repository)
    : MobilePushSyncTableHandlerBase<MobilePushPatientRecord>(repository)
{
    public override string TableName => SyncTableNames.Patients;
}
