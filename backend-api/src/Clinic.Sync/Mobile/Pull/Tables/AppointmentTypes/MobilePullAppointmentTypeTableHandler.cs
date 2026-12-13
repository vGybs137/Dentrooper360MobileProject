using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;

namespace Clinic.Sync.Mobile.Pull.Tables.AppointmentTypes;

public sealed class MobilePullAppointmentTypeTableHandler(
    IMobilePullSyncTableRepository<MobilePullAppointmentTypeRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullAppointmentTypeRecord>(repository)
{
    public override string TableName => SyncTableNames.AppointmentTypes;
}
