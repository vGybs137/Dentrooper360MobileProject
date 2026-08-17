using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Records;

namespace Clinic.Sync.Mobile.Pull.Tables.Locations;

public sealed class MobilePullLocationTableHandler(
    IMobilePullSyncTableRepository<MobilePullLocationRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullLocationRecord>(repository)
{
    public override string TableName => SyncTableNames.Locations;
}
