using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Tables.Locations;

public sealed class MobilePushLocationTableHandler(
    IMobilePushSyncTableRepository<MobilePushLocationRecord> repository)
    : MobilePushSyncTableHandlerBase<MobilePushLocationRecord>(repository)
{
    public override string TableName => SyncTableNames.Locations;
}
