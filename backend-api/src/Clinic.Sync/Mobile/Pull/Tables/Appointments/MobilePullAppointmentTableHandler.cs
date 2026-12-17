using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;

namespace Clinic.Sync.Mobile.Pull.Tables.Appointments;

public sealed class MobilePullAppointmentTableHandler(
    IMobilePullSyncTableRepository<MobilePullAppointmentRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullAppointmentRecord>(repository)
{
    public override string TableName => SyncTableNames.Appointments;
}
