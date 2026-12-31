using Xunit;

namespace Clinic.Tests.Persistence;

/// <summary>
/// Non-destructive review of the P1-04 outbox attribution migration source.
/// Does not apply the migration.
/// </summary>
public sealed class P104MigrationSourceReviewTests
{
    [Fact]
    public void AttributionMigration_AddsNullableOperatorColumnsWithoutBackfillOrDeletes()
    {
        string source = File.ReadAllText(FindMigrationPath());

        Assert.Contains("operator_id", source, StringComparison.Ordinal);
        Assert.Contains("operator_core_id", source, StringComparison.Ordinal);
        Assert.Contains("operator_session_id", source, StringComparison.Ordinal);
        Assert.Contains("branch_id", source, StringComparison.Ordinal);
        Assert.Contains("FK_mobile_sync_outbox_operator_tenant", source, StringComparison.Ordinal);
        Assert.Contains("CK_mobile_sync_outbox_operator_attribution", source, StringComparison.Ordinal);
        Assert.Contains("ReferentialAction.Restrict", source, StringComparison.Ordinal);
        Assert.Contains("nullable: true", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DropTable(", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DELETE FROM", source, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("UPDATE [mobile_sync_outbox]", source, StringComparison.OrdinalIgnoreCase);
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
