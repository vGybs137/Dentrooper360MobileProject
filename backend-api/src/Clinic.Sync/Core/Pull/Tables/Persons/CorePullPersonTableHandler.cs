using Clinic.Contracts.Sync.Core.Push.Persons;
using Clinic.Sync.Common.Tables;
using Clinic.Sync.Core.Pull.Abstraction;
using Clinic.Sync.Core.Push.Tables.Persons;

namespace Clinic.Sync.Core.Pull.Tables.Persons;

public sealed class CorePullPersonTableHandler(
    ICorePullSyncTableRepository<CorePushPersonPayload> repository)
    : CorePullSyncTableHandlerBase<CorePushPersonPayload>(repository)
{
    public override string TableName => SyncTableNames.Persons;
}
