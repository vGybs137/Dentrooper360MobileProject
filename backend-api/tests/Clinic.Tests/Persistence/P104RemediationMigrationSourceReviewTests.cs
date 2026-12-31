using Xunit;

namespace Clinic.Tests.Persistence;

/// <summary>
/// Non-destructive review of the P1-04 remediation outbox integrity migration source.
/// Does not apply the migration.
/// </summary>
public sealed class P104RemediationMigrationSourceReviewTests
{
    [Fact]
    public void RemediationMigration_AddsClaimedPayloadAndOpenRowUniquenessWithoutDeletes()
    {
        string source = File.ReadAllText(FindMigrationPath());

        Assert.Contains("claimed_payload", source, StringComparison.Ordinal);
        Assert.Contains("UX_mobile_sync_outbox_pending_entity", source, StringComparison.Ordinal);
        Assert.Contains("UX_mobile_sync_outbox_processing_entity", source, StringComparison.Ordinal);
        Assert.Contains("[status] = 0", source, StringComparison.Ordinal);
        Assert.Contains("[status] = 1", source, StringComparison.Ordinal);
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
                string[] matches = Directory.GetFiles(migrations, "*_FreezeClaimedOutboxPayloads.cs");
                string? migration = matches.FirstOrDefault(path =>
                    !path.EndsWith(".Designer.cs", StringComparison.OrdinalIgnoreCase));
                if (migration is not null)
                    return migration;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException("P1-04 remediation migration source was not found.");
    }
}
