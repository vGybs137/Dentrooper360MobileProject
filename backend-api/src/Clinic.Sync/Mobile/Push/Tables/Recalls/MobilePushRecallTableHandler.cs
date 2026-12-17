using Clinic.Contracts.Sync.Mobile.Push;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Push.Abstraction;
using Clinic.Sync.Mobile.Push.Records;

namespace Clinic.Sync.Mobile.Push.Tables.Recalls;

public sealed class MobilePushRecallTableHandler(
    IMobilePushSyncTableRepository<MobilePushRecallRecord> repository)
    : MobilePushSyncTableHandlerBase<MobilePushRecallRecord>(repository)
{
    public override string TableName => SyncTableNames.Recalls;
}
