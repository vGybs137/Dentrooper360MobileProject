using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;

namespace Clinic.Sync.Mobile.Pull.Tables.Locations;

public sealed class MobilePullLocationTableHandler(
    IMobilePullSyncTableRepository<MobilePullLocationRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullLocationRecord>(repository)
{
    public override string TableName => SyncTableNames.Locations;
}
