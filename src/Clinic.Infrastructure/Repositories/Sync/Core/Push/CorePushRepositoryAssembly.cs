using System.Reflection;

namespace Clinic.Infrastructure.Repositories.Sync.Core.Push;

public static class CorePushRepositoryAssembly
{
    public static Assembly Value { get; } = typeof(CorePushSyncTitleRepository).Assembly;
}
