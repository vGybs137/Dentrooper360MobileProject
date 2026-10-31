using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.Pull.Abstraction;

namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Persons;

public sealed class CorePullPersonTableHandler(
    ISyncChangeApplicator applicator,
    ILogger<CorePullPersonTableHandler> logger)
    : CorePullRowTableHandlerBase(applicator, logger)
{
    public override string TableName => SyncTableNames.Persons;
}
