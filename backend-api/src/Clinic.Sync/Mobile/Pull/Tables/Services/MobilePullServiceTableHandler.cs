using Clinic.Contracts.Sync.Mobile.Pull;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Mobile.Pull.Abstraction;

namespace Clinic.Sync.Mobile.Pull.Tables.Services;

public sealed class MobilePullServiceTableHandler(
    IMobilePullSyncTableRepository<MobilePullServiceRecord> repository)
    : MobilePullSyncTableHandlerBase<MobilePullServiceRecord>(repository)
{
    public override string TableName => SyncTableNames.Services;
}
