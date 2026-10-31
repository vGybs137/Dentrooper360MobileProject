using Dentrooper360SyncService.Sync.Common.Tables;
using Dentrooper360SyncService.Sync.Core.Pull.Abstraction;

namespace Dentrooper360SyncService.Sync.Core.Pull.Tables.Patients;

public sealed class CorePullPatientTableHandler(
    ISyncChangeApplicator applicator,
    ILogger<CorePullPatientTableHandler> logger)
    : CorePullRowTableHandlerBase(applicator, logger)
{
    public override string TableName => SyncTableNames.Patients;
}
