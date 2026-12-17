using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Tables.ProviderWorkingHours;

public sealed class MobilePushProviderWorkingHoursTableHandler(
    IMobilePushSyncTableRepository<MobilePushProviderWorkingHoursRecord> repository)
    : MobilePushSyncTableHandlerBase<MobilePushProviderWorkingHoursRecord>(repository)
{
    public override string TableName => SyncTableNames.ProviderWorkingHours;
}
