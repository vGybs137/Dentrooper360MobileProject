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

    [Fact]
    public void TenantRelationshipMigration_AddsCompositeProviderAndPairingKeys()
    {
        string source = File.ReadAllText(FindRemediationMigrationPath());

        Assert.Contains("principal_customer_id", source, StringComparison.Ordinal);
        Assert.Contains("CK_device_pairings_principal_customer_id", source, StringComparison.Ordinal);
        Assert.Contains("AK_device_pairings_id_principal_customer_id_device_id", source, StringComparison.Ordinal);
        Assert.Contains("FK_operator_sessions_provider_tenant", source, StringComparison.Ordinal);
        Assert.Contains("FK_operator_sessions_pairing_tenant_device", source, StringComparison.Ordinal);
        Assert.Contains("principalColumns: new[] { \"customer_id\", \"id\" }", source, StringComparison.Ordinal);
        Assert.Contains("principalColumns: new[] { \"id\", \"principal_customer_id\", \"device_id\" }", source, StringComparison.Ordinal);
        Assert.DoesNotContain("DropTable(", source, StringComparison.Ordinal);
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

    private static string FindRemediationMigrationPath()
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
                string[] matches = Directory.GetFiles(migrations, "*_HardenOperatorSessionTenantRelationships.cs");
                Assert.Single(matches);
                return matches[0];
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate the P1-03 migration source.");
    }
}
