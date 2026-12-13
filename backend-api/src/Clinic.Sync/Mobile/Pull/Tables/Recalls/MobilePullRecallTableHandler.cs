using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;

namespace Clinic.Sync.Mobile.Pull.Tables.Recalls;

public sealed class MobilePullRecallTableHandler(
    IMobilePullSyncTableRepository<MobilePullRecallRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullRecallRecord>(repository)
{
    public override string TableName => SyncTableNames.Recalls;
}
