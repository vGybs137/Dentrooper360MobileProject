using Clinic.Sync.Common.Tables;

namespace Clinic.Sync.Core.Push.Orchestration;

public sealed record CorePushTableDefinition(
    SyncTableDefinition Definition,
    Type PayloadType,
    Type PayloadValidatorType,
    Type HandlerType,
    Type RepositoryType);
