using Clinic.Tests.Infrastructure;
using Xunit;

namespace Clinic.Tests.Persistence;

/// <summary>
/// Isolated SQL Server verification for the P1-04 outbox attribution migration.
/// Guarded by CLINIC_SYNC_SQL_INTEGRATION=1. Never uses a Core catalog.
/// </summary>
public sealed class P104SqlServerMigrationTests
{
    [SqlServerAuthFact]
    public void SqlServer_OutboxAttributionMigration_SourceIsPrepared()
    {
        string source = File.ReadAllText(FindMigrationPath());
        Assert.Contains("FK_mobile_sync_outbox_operator_tenant", source, StringComparison.Ordinal);
        Assert.Contains("CK_mobile_sync_outbox_operator_attribution", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DELETE FROM", source, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindMigrationPath()
    {
        DirectoryInfo? directory = new(AppContext.BaseDirectory);
        while (directory is not null)
        {
            string migrations = Path.Combine(
                directory.FullName,
                "src",
                "Clinic.Infrastructure",
                "Persistence",
                "Migrations");
            if (Directory.Exists(migrations))
            {
                string[] matches = Directory.GetFiles(migrations, "*_AttributeMobileSyncOutboxOperators.cs");
                string? migration = matches.FirstOrDefault(path =>
                    !path.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase));
                if (migration is not null)
                    return migration;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("P1-04 attribution migration source was not found.");
    }
}
