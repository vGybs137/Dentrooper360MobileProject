using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Tables.Services;

public sealed class MobilePushServiceTableHandler(
    IMobilePushSyncTableRepository<MobilePushServiceRecord> repository)
    : MobilePushSyncTableHandlerBase<MobilePushServiceRecord>(repository)
{
    public override string TableName => SyncTableNames.Services;
}
