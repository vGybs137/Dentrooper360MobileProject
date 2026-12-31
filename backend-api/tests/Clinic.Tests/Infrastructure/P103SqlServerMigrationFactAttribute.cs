using Xunit;

namespace Clinic.Tests.Infrastructure;

/// <summary>
/// Isolated SQL Server P1-03 migration tests run only when
/// CLINIC_SYNC_SQL_INTEGRATION=1 is explicitly set.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public sealed class P103SqlServerMigrationFactAttribute : FactAttribute
{
    public P103SqlServerMigrationFactAttribute()
    {
        if (!string.Equals(
                Environment.GetEnvironmentVariable(SqlServerAuthFactAttribute.OptInEnvironmentVariable),
                "1",
                StringComparison.Ordinal))
        {
            Skip = "Set CLINIC_SYNC_SQL_INTEGRATION=1 after authorization to run isolated SQL Server P1-03 migration tests.";
        }
    }
}
