using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Tables.Appointments;

public sealed class MobilePushAppointmentTableHandler(
    IMobilePushSyncTableRepository<MobilePushAppointmentRecord> repository)
    : MobilePushSyncTableHandlerBase<MobilePushAppointmentRecord>(repository)
{
    public override string TableName => SyncTableNames.Appointments;
}
