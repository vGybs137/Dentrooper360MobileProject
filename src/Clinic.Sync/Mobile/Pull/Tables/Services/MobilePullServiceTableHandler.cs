using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;
using Clinic.Sync.Mobile.Pull.Records;

namespace Clinic.Sync.Mobile.Pull.Tables.Services;

public sealed class MobilePullServiceTableHandler(
    IMobilePullSyncTableRepository<MobilePullServiceRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullServiceRecord>(repository)
{
    public override string TableName => SyncTableNames.Services;
}
