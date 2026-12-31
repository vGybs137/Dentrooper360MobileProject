using Xunit;

namespace Clinic.Tests.Persistence;

/// <summary>
/// Non-destructive review of the P1-03 operator-session migration source.
/// Does not apply the migration.
/// </summary>
public sealed class P103MigrationSourceReviewTests
{
    [Fact]
    public void OperatorSessionMigration_RenamesTableAndRequiresOperatorIdentity()
    {
        string source = File.ReadAllText(FindMigrationPath());

        Assert.Contains("RenameTable(", source, StringComparison.Ordinal);
        Assert.Contains("newName: \"operator_sessions\"", source, StringComparison.Ordinal);
        Assert.Contains("PK_operator_sessions", source, StringComparison.Ordinal);
        Assert.Contains("FK_operator_sessions_operator_tenant", source, StringComparison.Ordinal);
        Assert.Contains("CK_operator_sessions_operator_id_not_empty", source, StringComparison.Ordinal);
        Assert.Contains("DELETE FROM [provider_sessions]", source, StringComparison.Ordinal);
        Assert.Contains("nullable: false", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DropTable(\r\n                name: \"provider_sessions\")", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DropTable(\n                name: \"provider_sessions\")", source, StringComparison.Ordinal);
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
                string[] matches = Directory.GetFiles(migrations, "*_RenameProviderSessionsToOperatorSessions.cs");
                Assert.Single(matches);
                return matches[0];
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the P1-03 migration source.");
    }
}
