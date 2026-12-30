using Xunit;

namespace Clinic.Tests.Infrastructure;

/// <summary>
/// Isolated SQL Server P1-01 migration tests run only when
/// CLINIC_SYNC_SQL_INTEGRATION=1 is explicitly set. Creating or resetting those
/// catalogs requires separate maintainer authorization.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class P101SqlServerMigrationFactAttribute : FactAttribute
{
    public const string OptInEnvironmentVariable = SqlServerAuthFactAttribute.OptInEnvironmentVariable;

    public P101SqlServerMigrationFactAttribute()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable(OptInEnvironmentVariable),
                "1",
                StringComparison.Ordinal))
        {
            Skip = $"Set {OptInEnvironmentVariable}=1 after authorization to run isolated SQL Server P1-01 migration tests.";
        }
    }
}
