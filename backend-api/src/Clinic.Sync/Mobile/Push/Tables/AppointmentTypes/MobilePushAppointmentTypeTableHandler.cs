using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Tables.AppointmentTypes;

public sealed class MobilePushAppointmentTypeTableHandler(
    IMobilePushSyncTableRepository<MobilePushAppointmentTypeRecord> repository)
    : MobilePushSyncTableHandlerBase<MobilePushAppointmentTypeRecord>(repository)
{
    public override string TableName => SyncTableNames.AppointmentTypes;
}
