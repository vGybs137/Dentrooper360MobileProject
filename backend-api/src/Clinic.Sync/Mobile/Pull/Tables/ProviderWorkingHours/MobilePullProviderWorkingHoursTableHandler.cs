using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;

namespace Clinic.Sync.Mobile.Pull.Tables.ProviderWorkingHours;

public sealed class MobilePullProviderWorkingHoursTableHandler(
    IMobilePullSyncTableRepository<MobilePullProviderWorkingHoursRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullProviderWorkingHoursRecord>(repository)
{
    public override string TableName => SyncTableNames.ProviderWorkingHours;
}
